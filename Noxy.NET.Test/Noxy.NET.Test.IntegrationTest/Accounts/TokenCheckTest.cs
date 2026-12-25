using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

public class TokenCheckTest
{
    private const string Person = "person@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GoodToken_SaysWhoAndWhatTheyMayDo()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        (_, ResponseAuthentication tokens) = await factory.SignUp(Music, Person);

        ResponseTokenCheck check = await factory.Check(Music, AccountsApiFactory.MediaPlayerSecret, tokens.AccessToken);

        Assert.True(check is { IsValid: true, HasAccess: true, IsAdministrator: false, Rights: 0, Email: Person });
        Assert.NotEqual(Guid.Empty, check.UserID);
    }

    [Fact]
    public async Task NoRole_IsValidWithoutAccess()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);
        (_, ResponseAuthentication tokens) = await factory.SignIn(Idle, Person);

        ResponseTokenCheck check = await factory.Check(Idle, AccountsApiFactory.IdleGameSecret, tokens.AccessToken);

        Assert.True(check is { IsValid: true, HasAccess: false });
    }

    [Fact]
    public async Task APersonAskedAbout_HasAccessUntilBanned_AndOnlyTheAppsSecretMayAsk()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        (_, ResponseAuthentication tokens) = await factory.SignUp(Music, Person);
        Guid userID = (await factory.Check(Music, AccountsApiFactory.MediaPlayerSecret, tokens.AccessToken)).UserID;

        ResponseTokenCheck before = await factory.CheckUser(Music, AccountsApiFactory.MediaPlayerSecret, userID);
        await factory.Query(x => x.User.ExecuteUpdateAsync(s => s.SetProperty(u => u.IsBanned, true), Token));
        ResponseTokenCheck after = await factory.CheckUser(Music, AccountsApiFactory.MediaPlayerSecret, userID);
        using HttpResponseMessage other = await factory.AskAboutUser(Music, AccountsApiFactory.IdleGameSecret, userID);

        Assert.True(before is { IsValid: true, HasAccess: true, Email: Person });
        Assert.True(after is { HasAccess: false });
        Assert.Equal(HttpStatusCode.Unauthorized, other.StatusCode);
    }

    [Fact]
    public async Task OtherAppsToken_IsInvalid()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        (_, ResponseAuthentication tokens) = await factory.SignUp(Music, Person);

        ResponseTokenCheck check = await factory.Check(Idle, AccountsApiFactory.IdleGameSecret, tokens.AccessToken);

        Assert.True(check is { IsValid: false, HasAccess: false, Email: "" });
        Assert.Equal(Guid.Empty, check.UserID);
    }

    [Fact]
    public async Task BannedPerson_IsInvalid()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        (_, ResponseAuthentication tokens) = await factory.SignUp(Music, Person);
        await factory.Query(x => x.User.ExecuteUpdateAsync(s => s.SetProperty(u => u.IsBanned, true), Token));

        ResponseTokenCheck check = await factory.Check(Music, AccountsApiFactory.MediaPlayerSecret, tokens.AccessToken);

        Assert.False(check.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong")]
    [InlineData("iiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiii")]
    public async Task OtherSecrets_AreRefused(string? secret)
    {
        using AccountsApiFactory factory = new();

        using HttpResponseMessage response = await factory.AskAbout(Music, secret, "anything");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Rubbish_IsInvalid()
    {
        using AccountsApiFactory factory = new();

        ResponseTokenCheck check = await factory.Check(Music, AccountsApiFactory.MediaPlayerSecret, "rubbish");

        Assert.False(check.IsValid);
    }
}
