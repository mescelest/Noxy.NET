using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.MediaPlayer.API.Hubs;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.Test.Accounts;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Api;

// What the media server does with what the login server says.
public class MediaAccessTest : IDisposable
{
    private const string Library = "/Media/Library";

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private DataContext Context()
    {
        return _factory.Services.GetRequiredService<IDbContextFactory<DataContext>>().CreateDbContext();
    }

    private async Task<HttpStatusCode> DeleteData(Guid userID, string secret)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"/AccountData/{userID}");
        request.Headers.Add("X-App-Secret", secret);
        using HttpResponseMessage response = await _factory.CreateClient().SendAsync(request, Token);

        return response.StatusCode;
    }

    [Fact]
    public async Task WithoutARole_EverythingIsRefused()
    {
        await _factory.Accounts.SetMode(AccountsApiFactory.IdleGame, RegistrationModeEnum.Open);
        await _factory.Accounts.SignUp(AccountsApiFactory.IdleGame, "player@example.com");
        await _factory.Accounts.SetMode(ApiFactory.App, RegistrationModeEnum.Closed);
        (_, ResponseAuthentication tokens) = await _factory.Accounts.SignIn(ApiFactory.App, "player@example.com");

        HttpResponseMessage response = await new MediaApiClient(_factory).GetPath(tokens.AccessToken, Library);

        Assert.Equal((HttpStatusCode.Forbidden, "NoAccess"), (response.StatusCode, await AccountsClient.ErrorCode(response)));
    }

    [Fact]
    public async Task ATokenForAnotherApp_IsRefused()
    {
        await _factory.Accounts.SetMode(AccountsApiFactory.IdleGame, RegistrationModeEnum.Open);
        (_, ResponseAuthentication tokens) = await _factory.Accounts.SignUp(AccountsApiFactory.IdleGame, "player@example.com");

        HttpResponseMessage response = await new MediaApiClient(_factory).GetPath(tokens.AccessToken, Library);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AccountData_DeletesWhatThePersonOwns_OnlyWithTheSecret()
    {
        MediaApiClient api = new(_factory);
        ApiAccount gone = await api.SignUp("gone@example.com");
        ApiAccount kept = await api.SignUp("kept@example.com");
        await new ApiSeeder(_factory).SeedMediaFile(gone.UserID);
        await new ApiSeeder(_factory).SeedMediaFile(kept.UserID);

        HttpStatusCode refused = await DeleteData(gone.UserID, AccountsApiFactory.IdleGameSecret);
        int before = await Context().MediaFile.CountAsync(x => x.UserID == gone.UserID, Token);
        HttpStatusCode accepted = await DeleteData(gone.UserID, AccountsApiFactory.MediaPlayerSecret);

        Assert.Equal((HttpStatusCode.Unauthorized, 1, HttpStatusCode.NoContent), (refused, before, accepted));
        Assert.Equal(0, await Context().MediaFile.CountAsync(x => x.UserID == gone.UserID, Token));
        Assert.False(await Context().User.AnyAsync(x => x.ID == gone.UserID, Token));
        Assert.Equal(1, await Context().MediaFile.CountAsync(x => x.UserID == kept.UserID, Token));
    }

    [Fact]
    public async Task AnOpenConnection_IsClosed_WhenThePersonLosesTheirRole()
    {
        MediaApiClient api = new(_factory);
        ApiAccount stays = await api.SignUp("stays@example.com");
        ApiAccount goes = await api.SignUp("goes@example.com");
        await using HubClient staying = await HubClient.Connect(_factory, stays.Token, "Laptop");
        await using HubClient going = await HubClient.Connect(_factory, goes.Token, "Phone");
        HubAccessWatcher watcher = _factory.Services.GetRequiredService<HubAccessWatcher>();

        await watcher.Sweep(Token);
        Assert.False(going.Closed.IsCompleted);
        await _factory.Accounts.Query(x => x.Membership.Where(m => m.UserID == goes.UserID).ExecuteUpdateAsync(s => s.SetProperty(m => m.RoleID, (Guid?)null), Token));
        await watcher.Sweep(Token);

        await going.Closed.WaitAsync(TimeSpan.FromSeconds(5), Token);
        Assert.False(staying.Closed.IsCompleted);
    }
}
