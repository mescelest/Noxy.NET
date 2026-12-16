using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.Shared.Server.Exceptions;
using Noxy.NET.Shared.Server.Models;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class RegistrationGateServiceTest
{
    private const string Email = "new@example.com";

    private readonly FakeStore _store = new();
    private readonly FakeTimeProvider _time = new();
    private readonly TestRegistration _registration;

    public RegistrationGateServiceTest()
    {
        _registration = new(_store, _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void SetMode(RegistrationModeEnum mode)
    {
        _store.ServerSetting.RegistrationMode = mode;
    }

    private string AddInvite(string email = Email, TimeSpan? expiresIn = null, bool revoked = false, bool used = false)
    {
        string code = _registration.Codes.NewCode();
        _store.InviteList.Add(new()
        {
            EmailBound = email,
            CodeHash = _registration.Codes.Hash(code),
            CreatedByUserID = Guid.CreateVersion7(),
            TimeExpires = _time.Now.UtcDateTime + (expiresIn ?? TimeSpan.FromHours(1)),
            TimeRevoked = revoked ? _time.Now.UtcDateTime : null,
            UsedByUserID = used ? Guid.CreateVersion7() : null
        });
        return code;
    }

    private Task<RegistrationDecision> Admit(string email = Email, string? inviteCode = null, string? setupKey = null, bool verifiedByProvider = false)
    {
        return _registration.Gate.Admit(new FakeUnitOfWork(_store), email, inviteCode, setupKey, verifiedByProvider, Token);
    }

    [Fact]
    public async Task Closed_Refuses()
    {
        SetMode(RegistrationModeEnum.Closed);

        await Assert.ThrowsAsync<RegistrationClosedException>(() => Admit());
    }

    [Fact]
    public async Task NoAdministratorInTheConfig_StaysClosed_EvenWhenOpen()
    {
        SetMode(RegistrationModeEnum.Open);
        _registration.Config.CurrentValue = new() { AdministratorEmailList = [] };

        await Assert.ThrowsAsync<RegistrationClosedException>(() => Admit());
    }

    [Fact]
    public async Task Open_Admits()
    {
        SetMode(RegistrationModeEnum.Open);

        RegistrationDecision decision = await Admit();

        Assert.Null(decision.InviteID);
        Assert.False(decision.MarkEmailVerified);
    }

    [Fact]
    public async Task InviteOnly_WithoutCode_Requires()
    {
        SetMode(RegistrationModeEnum.InviteOnly);

        await Assert.ThrowsAsync<InviteRequiredException>(() => Admit());
        await Assert.ThrowsAsync<InviteRequiredException>(() => Admit(inviteCode: "  "));
    }

    [Fact]
    public async Task InviteOnly_WithAValidCode_ReturnsTheInvite_WithoutConsumingIt()
    {
        SetMode(RegistrationModeEnum.InviteOnly);
        string code = AddInvite();

        RegistrationDecision decision = await Admit(inviteCode: code);

        Assert.Equal(_store.InviteList.Single().ID, decision.InviteID);
        Assert.Null(_store.InviteList.Single().UsedByUserID);
    }

    [Fact]
    public async Task InviteOnly_TheCodeIsMatchedIgnoringCaseOfTheEmail()
    {
        SetMode(RegistrationModeEnum.InviteOnly);
        string code = AddInvite("New@Example.com");

        Assert.NotNull((await Admit(Email, code)).InviteID);
    }

    [Fact]
    public async Task InviteOnly_WrongExpiredRevokedUsedOrOtherEmailCode_AllThrowTheSameException()
    {
        SetMode(RegistrationModeEnum.InviteOnly);
        string expired = AddInvite(expiresIn: TimeSpan.FromMinutes(-1));
        string revoked = AddInvite(revoked: true);
        string used = AddInvite(used: true);
        string other = AddInvite("someone.else@example.com");

        foreach (string code in new[] { "unknown", expired, revoked, used, other })
        {
            InvalidInviteException exception = await Assert.ThrowsAsync<InvalidInviteException>(() => Admit(inviteCode: code));
            Assert.Equal("The invite is not valid.", exception.Message);
        }
    }

    [Fact]
    public async Task AdministratorEmail_ByPassword_WithoutKey_Throws()
    {
        SetMode(RegistrationModeEnum.Closed);

        await Assert.ThrowsAsync<SetupKeyRequiredException>(() => Admit(TestRegistration.OwnerEmail));
    }

    [Fact]
    public async Task AdministratorEmail_ByPassword_WithAWrongKey_Throws()
    {
        await Assert.ThrowsAsync<SetupKeyRequiredException>(() => Admit(TestRegistration.OwnerEmail, setupKey: "wrong"));
    }

    [Fact]
    public async Task AdministratorEmail_WithNoKeyConfigured_CannotSignUpByPassword()
    {
        _registration.Config.CurrentValue = new() { AdministratorEmailList = [TestRegistration.OwnerEmail], SetupKey = string.Empty };

        await Assert.ThrowsAsync<SetupKeyRequiredException>(() => Admit(TestRegistration.OwnerEmail, setupKey: string.Empty));
    }

    [Theory]
    [InlineData(RegistrationModeEnum.Closed)]
    [InlineData(RegistrationModeEnum.InviteOnly)]
    [InlineData(RegistrationModeEnum.Open)]
    public async Task AdministratorEmail_WithTheKey_VerifiesTheEmail_InAnyMode(RegistrationModeEnum mode)
    {
        SetMode(mode);

        RegistrationDecision decision = await Admit(TestRegistration.OwnerEmail, setupKey: TestRegistration.SetupKey);

        Assert.True(decision.MarkEmailVerified);
        Assert.Null(decision.InviteID);
        Assert.Null(decision.RoleID);
    }

    [Fact]
    public async Task AdministratorEmail_FromGoogle_NeedsNoKey_AndIsAlreadyVerified()
    {
        SetMode(RegistrationModeEnum.Closed);

        RegistrationDecision decision = await Admit(TestRegistration.OwnerEmail, verifiedByProvider: true);

        Assert.False(decision.MarkEmailVerified);
    }

    [Fact]
    public async Task OrdinaryUser_GetsTheDefaultRole()
    {
        SetMode(RegistrationModeEnum.Open);
        EntityRole role = new() { Name = "Family", Rights = RightEnum.ManageInvites };
        _store.RoleList.Add(role);
        _store.ServerSetting.DefaultRoleID = role.ID;

        Assert.Equal(role.ID, (await Admit()).RoleID);
    }

    [Fact]
    public async Task ADefaultRoleThatIsGone_GivesNoRole()
    {
        SetMode(RegistrationModeEnum.Open);
        _store.ServerSetting.DefaultRoleID = Guid.CreateVersion7();

        Assert.Null((await Admit()).RoleID);
    }
}
