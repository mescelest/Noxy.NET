using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

public class SignInTest
{
    private const string Person = "person@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Owner_NeedsTheSetupKey_AndIsAdministratorEverywhere()
    {
        using AccountsApiFactory factory = new();
        RequestSignUp withoutKey = new() { Email = AccountsApiFactory.OwnerEmail, Password = AccountsApiFactory.Password };
        using HttpResponseMessage refused = await factory.CreateClient().PostAsJsonAsync($"/apps/{Music}/Auth/SignUp", withoutKey, Token);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        foreach (string app in (string[])[Music, Idle, "accounts"])
        {
            ResponseAccess access = await (await factory.Owner(app)).Access(app);

            Assert.True(access is { HasAccess: true, IsOwner: true, IsAdministrator: true });
            Assert.Equal((int)AppRightEnum.All, access.Rights);
        }
    }

    [Theory]
    [InlineData(Music)]
    [InlineData("accounts")]
    public async Task ClosedApp_RefusesANewAccount(string app)
    {
        using AccountsApiFactory factory = new();

        using HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync($"/apps/{app}/Auth/SignUp", AccountsClient.SignUpRequest(Person), Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("registration-closed", await AccountsClient.ErrorCode(response));
    }

    [Fact]
    public async Task OpenApp_GivesTheDefaultRole()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);

        ResponseAccess access = await (await factory.SignUp(Music, Person)).Client.Access(Music);

        Assert.Equal("User", access.RoleName);
        Assert.True(access is { HasAccess: true, IsAdministrator: false, IsOwner: false, Rights: 0 });
    }

    [Theory]
    [InlineData(RegistrationModeEnum.Open, true)]
    [InlineData(RegistrationModeEnum.Closed, false)]
    public async Task AccountFromAnotherApp_GetsARoleOnlyWhereTheAppIsOpen(RegistrationModeEnum mode, bool hasAccess)
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SetMode(Idle, mode);
        await factory.SignUp(Music, Person);

        ResponseAccess access = await (await factory.SignIn(Idle, Person)).Client.Access(Idle);

        Assert.Equal(hasAccess, access.HasAccess);
    }

    [Fact]
    public async Task SignUp_WithAnEmailThatHasAnAccount_IsAConflict()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SetMode(Idle, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);

        using HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync($"/apps/{Idle}/Auth/SignUp", AccountsClient.SignUpRequest("Person@Example.com"), Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Google_FollowsTheSignUpRules()
    {
        using AccountsApiFactory factory = new();
        factory.CreateClient().Dispose();

        using HttpResponseMessage closed = await factory.CreateClient().PostAsJsonAsync($"/apps/{Music}/Auth/Google", AccountsClient.GoogleRequest(Person), Token);
        using HttpResponseMessage accounts = await factory.CreateClient().PostAsJsonAsync("/apps/accounts/Auth/Google", AccountsClient.GoogleRequest(Person), Token);
        using HttpResponseMessage owner = await factory.CreateClient().PostAsJsonAsync("/apps/accounts/Auth/Google", AccountsClient.GoogleRequest(AccountsApiFactory.OwnerEmail), Token);

        Assert.Equal(HttpStatusCode.Forbidden, closed.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, accounts.StatusCode);
        Assert.Equal(HttpStatusCode.OK, owner.StatusCode);
    }

    [Fact]
    public async Task Google_SignInOnly_MakesNoAccount_ExceptTheOwners()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, "known@example.com");
        await factory.Query(x => x.User.ExecuteUpdateAsync(s => s.SetProperty(u => u.IsEmailVerified, true), Token));

        Task<HttpResponseMessage> Google(string email)
        {
            RequestSignInGoogle request = AccountsClient.GoogleRequest(email);
            request.IsSignInOnly = true;

            return factory.CreateClient().PostAsJsonAsync($"/apps/{Music}/Auth/Google", request, Token);
        }

        using HttpResponseMessage stranger = await Google(Person);
        using HttpResponseMessage owner = await Google(AccountsApiFactory.OwnerEmail);
        using HttpResponseMessage known = await Google("known@example.com");

        Assert.Equal("registration-closed", await AccountsClient.ErrorCode(stranger));
        Assert.False(await factory.Query(x => x.User.AnyAsync(u => u.Email == Person, Token)));
        Assert.Equal(HttpStatusCode.OK, owner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, known.StatusCode);
    }

    [Fact]
    public async Task SignOut_EndsThatRefreshTokenOnly()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        (HttpClient client, ResponseAuthentication first) = await factory.SignUp(Music, Person);
        (_, ResponseAuthentication second) = await factory.SignIn(Music, Person);

        using HttpResponseMessage signOut = await client.PostAsJsonAsync($"/apps/{Music}/Auth/SignOut", new RequestRefresh { RefreshToken = first.RefreshToken }, Token);
        using HttpResponseMessage other = await client.PostAsJsonAsync($"/apps/{Music}/Auth/Refresh", new RequestRefresh { RefreshToken = second.RefreshToken }, Token);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
        Assert.NotNull(await factory.Query(x => x.RefreshToken.OrderBy(t => t.ID).Select(t => t.TimeRevoked).FirstAsync(Token)));
    }

    [Fact]
    public async Task WrongPassword_IsRefused()
    {
        using AccountsApiFactory factory = new();
        await factory.Owner(Music);

        using HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync($"/apps/{Music}/Auth/SignIn", new RequestSignIn { Email = AccountsApiFactory.OwnerEmail, Password = "not-the-password-at-all" }, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_OfOneApp_IsRefusedByAnother()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        (HttpClient client, ResponseAuthentication tokens) = await factory.SignUp(Music, Person);

        using HttpResponseMessage access = await client.GetAsync($"/apps/{Idle}/Access", Token);
        using HttpResponseMessage refresh = await client.PostAsJsonAsync($"/apps/{Idle}/Auth/Refresh", new RequestRefresh { RefreshToken = tokens.RefreshToken }, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, access.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Refresh_Rotates()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        (HttpClient client, ResponseAuthentication tokens) = await factory.SignUp(Music, Person);
        RequestRefresh request = new() { RefreshToken = tokens.RefreshToken };

        using HttpResponseMessage first = await client.PostAsJsonAsync($"/apps/{Music}/Auth/Refresh", request, Token);
        using HttpResponseMessage second = await client.PostAsJsonAsync($"/apps/{Music}/Auth/Refresh", request, Token);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
    }

    [Fact]
    public async Task RegistrationMode_IsTheApps()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.InviteOnly);
        await factory.Owner(Music);

        ResponseRegistrationMode? mode = await factory.CreateClient().GetFromJsonAsync<ResponseRegistrationMode>($"/apps/{Music}/Auth/RegistrationMode", Token);

        Assert.Equal(RegistrationModeEnum.InviteOnly, mode!.Mode);
    }
}
