using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class InviteHandlerTest
{
    private const string Email = "new@example.com";

    private readonly FakeStore _store = new();
    private readonly FakeTimeProvider _time = new();
    private readonly TestRegistration _registration;
    private readonly FakeUnitOfWorkFactory _factory;
    private readonly FakeMailSender _mail = new();
    private readonly EntityUser _creator = new() { Email = "creator@example.com" };

    public InviteHandlerTest()
    {
        _factory = new(_store);
        _registration = new(_store, _time);
        _store.UserList.Add(_creator);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ResponseInviteCreated> Create(string email = Email, int minutes = 60)
    {
        return new HandlerInviteCreate(_factory, _registration.Codes, _registration.Config, new FakeOptionsMonitor<ConfigMail>(new()), _mail, new("Magpie"), _time).Handle(new(_creator.ID, email, minutes), Token).AsTask();
    }

    private Task<List<ResponseInvite>> List()
    {
        return new HandlerInviteList(_factory, _time).Handle(new(_creator.ID), Token).AsTask();
    }

    [Fact]
    public async Task Create_StoresAHashAndNotTheCode_AndTheGateAcceptsTheCodeForThatEmail()
    {
        ResponseInviteCreated created = await Create("  New@Example.com ");

        EntityInvite stored = Assert.Single(_store.InviteList);
        Assert.NotEqual(created.Code, stored.CodeHash);
        Assert.Equal(_registration.Codes.Hash(created.Code), stored.CodeHash);
        Assert.Equal(Email, stored.EmailBound);
        Assert.Equal(_creator.ID, stored.CreatedByUserID);
        Assert.Equal(_time.Now.UtcDateTime.AddMinutes(60), stored.TimeExpires);
        Assert.Equal(created.TimeExpires, stored.TimeExpires);

        _store.ServerSetting.RegistrationMode = RegistrationModeEnum.InviteOnly;
        RegistrationDecision decision = await _registration.Gate.Admit(new FakeUnitOfWork(_store), Email, created.Code, null, false, Token);
        Assert.Equal(stored.ID, decision.InviteID);
    }

    [Theory]
    [InlineData(MailOutcomeEnum.NotConfigured)]
    [InlineData(MailOutcomeEnum.Sent)]
    [InlineData(MailOutcomeEnum.Failed)]
    public async Task Create_MailsTheCodeToTheAddress_AndReportsTheOutcome(MailOutcomeEnum outcome)
    {
        _mail.Outcome = outcome;

        ResponseInviteCreated created = await Create("  New@Example.com ");

        Assert.Equal((outcome, Email), (created.Mail, created.Email));
        (string To, string Subject, string Body) sent = Assert.Single(_mail.SentList);
        Assert.Equal(Email, sent.To);
        Assert.Contains(created.Code, sent.Body);
        Assert.Single(_store.InviteList);
    }

    // What pasting from a mail client gives. Sign-up compares the whole address, so only the address itself may be stored.
    [Theory]
    [InlineData("Jane <New@Example.com>")]
    [InlineData("\"Jane Doe\" <new@example.com>")]
    [InlineData("<new@example.com>")]
    public async Task Create_KeepsOnlyTheAddress_WhenItCameWithAName(string entered)
    {
        ResponseInviteCreated created = await Create(entered);

        Assert.Equal(Email, Assert.Single(_store.InviteList).EmailBound);
        Assert.Equal(Email, created.Email);
        Assert.Equal(Email, Assert.Single(_mail.SentList).To);
    }

    [Fact]
    public async Task Create_SendsAfterTheInviteIsSaved()
    {
        int savedWhenSending = -1;
        _mail.OnSend = () => savedWhenSending = _store.InviteList.Count;

        await Create();

        Assert.Equal(1, savedWhenSending);
    }

    [Fact]
    public async Task Create_RefusesAnExpiryOutsideTheList()
    {
        await Assert.ThrowsAsync<InvalidInviteExpiryException>(() => Create(minutes: 61));

        Assert.Empty(_store.InviteList);
    }

    [Fact]
    public async Task Create_FollowsTheConfiguredChoices()
    {
        _registration.Config.CurrentValue = new() { AdministratorEmailList = ["a@example.com"], InviteExpiryMinutesList = [5], InviteExpiryDefaultMinutes = 5 };

        await Create(minutes: 5);
        await Assert.ThrowsAsync<InvalidInviteExpiryException>(() => Create(minutes: 60));
    }

    [Fact]
    public async Task List_ShowsTheStatusFromTheClock_AndWhoUsedEach()
    {
        EntityUser invitee = new() { Email = "invitee@example.com" };
        _store.UserList.Add(invitee);
        await Create("a@example.com", 10);
        await Create("b@example.com");
        await Create("c@example.com");
        await Create("d@example.com");
        EntityInvite used = _store.InviteList.Single(x => x.EmailBound == "b@example.com");
        used.UsedByUserID = invitee.ID;
        _store.InviteList.Single(x => x.EmailBound == "c@example.com").TimeRevoked = _time.Now.UtcDateTime;
        _time.Now = _time.Now.AddMinutes(30);

        Dictionary<string, ResponseInvite> byEmail = (await List()).ToDictionary(x => x.Email);

        Assert.Equal(InviteStatusEnum.Expired, byEmail["a@example.com"].Status);
        Assert.Equal(InviteStatusEnum.Used, byEmail["b@example.com"].Status);
        Assert.Equal("invitee@example.com", byEmail["b@example.com"].UsedByEmail);
        Assert.Equal(InviteStatusEnum.Revoked, byEmail["c@example.com"].Status);
        Assert.Equal(InviteStatusEnum.Waiting, byEmail["d@example.com"].Status);
    }

    [Fact]
    public async Task Revoke_AWaitingInvite_ThenTheGateRefusesIt()
    {
        ResponseInviteCreated created = await Create();
        _store.ServerSetting.RegistrationMode = RegistrationModeEnum.InviteOnly;

        await new HandlerInviteRevoke(_factory, _time).Handle(new(created.ID), Token).AsTask();

        await Assert.ThrowsAsync<InvalidInviteException>(() => _registration.Gate.Admit(new FakeUnitOfWork(_store), Email, created.Code, null, false, Token));
    }

    [Fact]
    public async Task Revoke_AUsedInvite_ChangesNothing_AndAsksTwiceIsNotAnError()
    {
        ResponseInviteCreated created = await Create();
        EntityInvite stored = _store.InviteList.Single();
        stored.UsedByUserID = Guid.CreateVersion7();
        HandlerInviteRevoke handler = new(_factory, _time);

        await handler.Handle(new(created.ID), Token).AsTask();
        await handler.Handle(new(created.ID), Token).AsTask();

        Assert.Null(stored.TimeRevoked);
    }

    [Fact]
    public async Task Revoke_UnknownInvite_Throws()
    {
        await Assert.ThrowsAsync<InviteNotFoundException>(() => new HandlerInviteRevoke(_factory, _time).Handle(new(Guid.CreateVersion7()), Token).AsTask());
    }

    [Fact]
    public async Task Options_ReturnTheConfiguredChoices()
    {
        ResponseInviteOptions options = await new HandlerInviteOptions(_registration.Config).Handle(new(), Token).AsTask();

        Assert.Equal([10, 60, 1440, 10080], options.ExpiryMinutesList);
        Assert.Equal(1440, options.DefaultMinutes);
    }
}
