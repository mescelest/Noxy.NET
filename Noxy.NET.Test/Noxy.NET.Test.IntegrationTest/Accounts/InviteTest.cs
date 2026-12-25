using System.Net;

namespace Noxy.NET.Test.Accounts;

public class InviteTest
{
    private const string Person = "person@example.com";
    private const string Other = "other@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Invite_MailsTheCode_AndItLetsTheAddressSignUp()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.InviteOnly);
        HttpClient owner = await factory.Owner(Music);

        ResponseInviteCreated invite = await owner.Invite(Music, "Person <Person@Example.com>");

        Assert.Equal(Person, invite.Email);
        Assert.Equal(MailOutcomeEnum.Sent, invite.Mail);
        (string to, string subject, string body) = Assert.Single(factory.Mail.SentList);
        Assert.Equal(Person, to);
        Assert.Contains("Noxy Music", subject);
        Assert.Contains(invite.Code, body);
        Assert.Contains("https://music.example.com", body);
        Assert.True((await (await factory.SignUp(Music, Person, invite.Code)).Client.Access(Music)).HasAccess);
        ResponseInvite listed = Assert.Single((await owner.GetFromJsonAsync<List<ResponseInvite>>($"/apps/{Music}/Invites", Token))!);
        Assert.Equal((InviteStatusEnum.Used, Person), (listed.Status, listed.UsedByEmail));
    }

    [Fact]
    public async Task Invite_ForOneApp_DoesNotOpenAnother()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.InviteOnly);
        await factory.SetMode(Idle, RegistrationModeEnum.InviteOnly);
        ResponseInviteCreated invite = await (await factory.Owner(Music)).Invite(Music, Person);

        using HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync($"/apps/{Idle}/Auth/SignUp", AccountsClient.SignUpRequest(Person, invite.Code), Token);

        Assert.Equal("invite-invalid", await AccountsClient.ErrorCode(response));
    }

    [Fact]
    public async Task Invite_OfAnExistingAccount_GivesTheRole_AndMailsSo()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);
        HttpClient owner = await factory.Owner(Idle);

        ResponseInviteCreated invite = await owner.Invite(Idle, Person);

        Assert.True(invite is { IsGranted: true, Code: "" });
        Assert.Equal("You now have access to Noxy Idle", Assert.Single(factory.Mail.SentList).Subject);
        Assert.True((await (await factory.SignIn(Idle, Person)).Client.Access(Idle)).HasAccess);
    }

    [Fact]
    public async Task Invite_WithoutTheRight_IsForbidden()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        HttpClient person = (await factory.SignUp(Music, Person)).Client;

        using HttpResponseMessage create = await person.PostAsJsonAsync($"/apps/{Music}/Invites", new RequestInviteCreate { Email = Other, ExpiryMinutes = 60 }, Token);
        using HttpResponseMessage list = await person.GetAsync($"/apps/{Music}/Invites", Token);

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
    }

    [Fact]
    public async Task Invite_OfSomeoneRemoved_NeedsManageUsers()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Other);
        await factory.SignUp(Music, Person);
        await factory.GiveRole(Music, Other, AppRightEnum.Invite);
        await factory.TakeRole(Music, Person);
        HttpClient inviter = (await factory.SignIn(Music, Other)).Client;

        using HttpResponseMessage response = await inviter.PostAsJsonAsync($"/apps/{Music}/Invites", new RequestInviteCreate { Email = Person, ExpiryMinutes = 60 }, Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True((await (await factory.Owner(Music)).Invite(Music, Person)).IsGranted);
    }

    [Fact]
    public async Task Redeem_GivesTheRole_OnlyForTheCallersEmail()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        HttpClient owner = await factory.Owner(Idle);
        // Invited before there is an account, so there is a code to redeem.
        ResponseInviteCreated invite = await owner.Invite(Idle, Person);
        HttpClient other = (await factory.SignUp(Music, Other)).Client;
        HttpClient person = (await factory.SignUp(Music, Person)).Client;
        other = (await factory.SignIn(Idle, Other)).Client;
        person = (await factory.SignIn(Idle, Person)).Client;
        RequestRedeemCode request = new() { Code = invite.Code };

        using HttpResponseMessage wrong = await other.PostAsJsonAsync($"/apps/{Idle}/Access/Redeem", request, Token);
        using HttpResponseMessage right = await person.PostAsJsonAsync($"/apps/{Idle}/Access/Redeem", request, Token);

        Assert.Equal("invite-invalid", await AccountsClient.ErrorCode(wrong));
        right.EnsureSuccessStatusCode();
        Assert.True((await person.Access(Idle)).HasAccess);
    }

    [Fact]
    public async Task Revoke_OfSomeoneElsesInvite_NeedsManageUsers()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Other);
        await factory.GiveRole(Music, Other, AppRightEnum.Invite);
        HttpClient owner = await factory.Owner(Music);
        ResponseInviteCreated invite = await owner.Invite(Music, Person);
        HttpClient inviter = (await factory.SignIn(Music, Other)).Client;

        using HttpResponseMessage refused = await inviter.DeleteAsync($"/apps/{Music}/Invites/{invite.ID}", Token);
        using HttpResponseMessage revoked = await owner.DeleteAsync($"/apps/{Music}/Invites/{invite.ID}", Token);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
    }
}
