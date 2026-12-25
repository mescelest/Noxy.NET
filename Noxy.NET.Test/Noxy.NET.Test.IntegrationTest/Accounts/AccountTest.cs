using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

public class AccountTest
{
    private const string Person = "person@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // A person in both apps, and the owner on the login server itself.
    private static async Task<(AccountsApiFactory Factory, HttpClient Owner, Guid Person, ResponseAuthentication OnMusic, ResponseAuthentication OnIdle)> Start()
    {
        AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SetMode(Idle, RegistrationModeEnum.Open);
        (_, ResponseAuthentication music) = await factory.SignUp(Music, Person);
        (_, ResponseAuthentication idle) = await factory.SignIn(Idle, Person);

        return (factory, await factory.Owner("accounts"), await factory.UserID(Person), music, idle);
    }

    private static Task<HttpResponseMessage> Post(HttpClient owner, Guid id, string action)
    {
        return owner.PostAsync($"/apps/accounts/Accounts/{id}/{action}", null, Token);
    }

    [Fact]
    public async Task List_ShowsEveryAccountAndItsApps()
    {
        (AccountsApiFactory factory, HttpClient owner, _, _, _) = await Start();
        using AccountsApiFactory owned = factory;

        List<ResponseAccount> accounts = (await owner.GetFromJsonAsync<List<ResponseAccount>>("/apps/accounts/Accounts", Token))!;

        Assert.Equal([Person, AccountsApiFactory.OwnerEmail], accounts.Select(x => x.Email));
        Assert.Equal([Idle, Music], accounts[0].AppList.Select(x => x.AppKey));
        Assert.True(accounts[1] is { IsOwner: true, AppList.Count: 0 });
    }

    [Fact]
    public async Task Ban_ShutsEveryApp_AtOnce()
    {
        (AccountsApiFactory factory, HttpClient owner, Guid person, ResponseAuthentication music, ResponseAuthentication idle) = await Start();
        using AccountsApiFactory owned = factory;

        (await Post(owner, person, "Ban")).EnsureSuccessStatusCode();

        foreach ((string app, string secret, ResponseAuthentication tokens) in (List<(string, string, ResponseAuthentication)>)
                 [(Music, AccountsApiFactory.MediaPlayerSecret, music), (Idle, AccountsApiFactory.IdleGameSecret, idle)])
        {
            using HttpResponseMessage signIn = await factory.CreateClient().PostAsJsonAsync($"/apps/{app}/Auth/SignIn", new RequestSignIn { Email = Person, Password = AccountsApiFactory.Password }, Token);
            using HttpResponseMessage refresh = await factory.CreateClient().PostAsJsonAsync($"/apps/{app}/Auth/Refresh", new RequestRefresh { RefreshToken = tokens.RefreshToken }, Token);

            Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
            Assert.False((await factory.Check(app, secret, tokens.AccessToken)).IsValid);
        }
    }

    [Fact]
    public async Task Unban_LetsThemBackWithTheirRoles()
    {
        (AccountsApiFactory factory, HttpClient owner, Guid person, _, _) = await Start();
        using AccountsApiFactory owned = factory;
        (await Post(owner, person, "Ban")).EnsureSuccessStatusCode();

        (await Post(owner, person, "Unban")).EnsureSuccessStatusCode();

        Assert.True((await (await factory.SignIn(Idle, Person)).Client.Access(Idle)).HasAccess);
    }

    [Fact]
    public async Task Delete_RemovesTheirDataInEveryApp_ThenTheAccount()
    {
        (AccountsApiFactory factory, HttpClient owner, Guid person, _, _) = await Start();
        using AccountsApiFactory owned = factory;

        using HttpResponseMessage response = await owner.DeleteAsync($"/apps/accounts/Accounts/{person}", Token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["idle.example.com", "music.example.com"], factory.Apps.RequestList.Select(x => x.Address.Host).Order());
        Assert.False(await factory.Query(x => x.User.AnyAsync(u => u.ID == person, Token)));
        Assert.False(await factory.Query(x => x.Membership.AnyAsync(m => m.UserID == person, Token)));
    }

    [Fact]
    public async Task Delete_WhenOneServiceFails_KeepsTheAccountBanned_AndARepeatFinishes()
    {
        (AccountsApiFactory factory, HttpClient owner, Guid person, _, _) = await Start();
        using AccountsApiFactory owned = factory;
        factory.Apps.FailingHostList.Add("idle.example.com");

        using HttpResponseMessage failed = await owner.DeleteAsync($"/apps/accounts/Accounts/{person}", Token);

        Assert.Equal(HttpStatusCode.BadGateway, failed.StatusCode);
        Assert.Contains("Noxy Idle", await failed.Content.ReadAsStringAsync(Token));
        Assert.True(await factory.Query(x => x.User.Where(u => u.ID == person).Select(u => u.IsBanned).SingleAsync(Token)));

        factory.Apps.FailingHostList.Clear();
        factory.Apps.RequestList.Clear();
        using HttpResponseMessage finished = await owner.DeleteAsync($"/apps/accounts/Accounts/{person}", Token);

        Assert.Equal(HttpStatusCode.NoContent, finished.StatusCode);
        Assert.Equal("idle.example.com", Assert.Single(factory.Apps.RequestList).Address.Host);
    }

    [Fact]
    public async Task OnlyTheOwner()
    {
        (AccountsApiFactory factory, HttpClient owner, Guid person, _, _) = await Start();
        using AccountsApiFactory owned = factory;
        HttpClient ownerOnMusic = await factory.Owner(Music);
        (await ownerOnMusic.PutRole(Music, person, await factory.RoleID(Music, "Administrator"))).EnsureSuccessStatusCode();
        HttpClient administrator = (await factory.SignIn("accounts", Person)).Client;

        using HttpResponseMessage response = await administrator.GetAsync("/apps/accounts/Accounts", Token);
        using HttpResponseMessage elsewhere = await ownerOnMusic.GetAsync($"/apps/{Music}/Accounts", Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, elsewhere.StatusCode);
    }

    [Fact]
    public async Task TheOwner_CannotBeBannedOrDeleted()
    {
        (AccountsApiFactory factory, HttpClient owner, _, _, _) = await Start();
        using AccountsApiFactory owned = factory;
        Guid self = await factory.UserID(AccountsApiFactory.OwnerEmail);

        using HttpResponseMessage banned = await Post(owner, self, "Ban");
        using HttpResponseMessage deleted = await owner.DeleteAsync($"/apps/accounts/Accounts/{self}", Token);

        Assert.Equal(HttpStatusCode.Forbidden, banned.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deleted.StatusCode);
    }
}
