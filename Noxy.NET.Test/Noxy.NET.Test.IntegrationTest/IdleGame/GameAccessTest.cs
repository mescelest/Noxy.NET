using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.IdleGame.ServerPersistence;
using Noxy.NET.Test.Accounts;

namespace Noxy.NET.Test.IdleGame;

// What the game server does with what the login server says.
public class GameAccessTest : IDisposable
{
    private const string Player = "player@example.com";
    private static readonly TimeSpan PastTheMemory = TimeSpan.FromSeconds(31);

    private readonly GameApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<HttpStatusCode> Read(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync("/game", Token);

        return response.StatusCode;
    }

    private Task<int> Games()
    {
        return _factory.Services.GetRequiredService<IDbContextFactory<ServerDataContext>>().CreateDbContext().Game.CountAsync(Token);
    }

    private async Task<HttpStatusCode> DeleteData(Guid userID, string secret)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"/AccountData/{userID}");
        request.Headers.Add("X-App-Secret", secret);
        using HttpResponseMessage response = await _factory.CreateClient().SendAsync(request, Token);

        return response.StatusCode;
    }

    [Fact]
    public async Task Status_SaysWhereTheAccountsAre()
    {
        ResponseServerStatus? status = await _factory.CreateClient().GetFromJsonAsync<ResponseServerStatus>("/Auth/Status", Token);

        Assert.Equal(("Noxy.NET.IdleGame", "http://localhost/apps/idlegame"), (status!.Name, status.AccountsAddress));
    }

    [Theory]
    [InlineData("/Auth/SignIn")]
    [InlineData("/Auth/SignUp")]
    public async Task TheGameServer_SignsNobodyIn(string path)
    {
        using HttpResponseMessage response = await _factory.CreateClient().PostAsJsonAsync(path, new { email = Player, password = GameApiFactory.Password }, Token);

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task ATokenForAnotherApp_IsRefused()
    {
        await _factory.Accounts.SetMode(AccountsApiFactory.MediaPlayer, RegistrationModeEnum.Open);
        ResponseAuthentication tokens = (await _factory.Accounts.SignUp(AccountsApiFactory.MediaPlayer, Player)).Tokens;
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, await Read(client));
    }

    [Fact]
    public async Task ARoleTakenAway_TellsWithinHalfAMinute()
    {
        using HttpClient client = await _factory.SignUp();
        Assert.Equal(HttpStatusCode.OK, await Read(client));
        await _factory.Accounts.Query(x => x.Membership.ExecuteUpdateAsync(s => s.SetProperty(m => m.RoleID, (Guid?)null), Token));
        Assert.Equal(HttpStatusCode.OK, await Read(client));

        _factory.Clock.Advance(PastTheMemory);
        using HttpResponseMessage response = await client.GetAsync("/game", Token);

        Assert.Equal((HttpStatusCode.Forbidden, "NoAccess"), (response.StatusCode, await AccountsClient.ErrorCode(response)));
    }

    [Fact]
    public async Task WithTheLoginServerAway_WhatIsRememberedHolds_ThenNobodyGetsIn()
    {
        using HttpClient client = await _factory.SignUp();
        Assert.Equal(HttpStatusCode.OK, await Read(client));

        _factory.IsAccountsCut = true;
        Assert.Equal(HttpStatusCode.OK, await Read(client));
        _factory.Clock.Advance(PastTheMemory);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, await Read(client));
    }

    [Fact]
    public async Task AccountData_IsDeleted_OnlyWithTheSecret()
    {
        using HttpClient client = await _factory.SignUp();
        await Read(client);
        Guid userID = await _factory.Accounts.Query(x => x.User.Where(u => u.Email == Player).Select(u => u.ID).SingleAsync(Token));

        Assert.Equal(HttpStatusCode.Unauthorized, await DeleteData(userID, AccountsApiFactory.MediaPlayerSecret));
        Assert.Equal(1, await Games());
        Assert.Equal(HttpStatusCode.NoContent, await DeleteData(userID, AccountsApiFactory.IdleGameSecret));
        Assert.Equal(0, await Games());
    }
}
