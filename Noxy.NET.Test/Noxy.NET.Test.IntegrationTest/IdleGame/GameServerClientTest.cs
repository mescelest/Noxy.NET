using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Storage;
using Noxy.NET.Test.Accounts;
using Noxy.NET.Test.SharedClient;

namespace Noxy.NET.Test.IdleGame;

public class GameServerClientTest : IDisposable
{
    private const string Address = "http://localhost";
    private const string Email = "player@example.com";
    private static readonly ClientKeys Keys = new("address", "addressList", "refreshToken", "signInMethod");

    private readonly GameApiFactory _factory = new();
    private readonly MemorySecretStore _secrets = new();
    private readonly FakeGoogleSignInService _google = new();

    // The app's own clock: moved back, it takes an expired token for a good one and sends it.
    private readonly FrozenTimeProvider _appClock = new();
    private ISessionService _session = null!;

    public void Dispose() => _factory.Dispose();

    private async Task<GameServerClient> Client(HttpMessageHandler? handler = null)
    {
        await _factory.Accounts.SetMode(GameApiFactory.App, RegistrationModeEnum.Open);
        HttpMessageHandler route = new RoutingHandler(_factory.Server.CreateHandler(), _factory.Accounts.Server.CreateHandler());
        if (handler is DelegatingHandler delegating)
        {
            delegating.InnerHandler = route;
            route = delegating;
        }

        HttpClient http = new(route);
        ServerAddressStorage address = new(new MemoryKeyValueStore(), Keys);
        await address.TryAddress(Address);
        AuthApiClient auth = new(http, address, new("IdleGame", "Noxy.NET.IdleGame"));
        _session = new SessionService(auth, _google, new SessionStorage(_secrets, Keys), address, _appClock);

        return new(http, _session, address);
    }

    private async Task<GameServerClient> SignedUp(HttpMessageHandler? handler = null)
    {
        GameServerClient client = await Client(handler);
        await _session.SignUp(Email, GameApiFactory.Password);

        return client;
    }

    // A token the server has let expire, held by an app that does not know it.
    private async Task<GameServerClient> WithAnExpiredToken(HttpMessageHandler? handler = null)
    {
        _appClock.Advance(TimeSpan.FromHours(-2));
        _factory.Clock.Advance(TimeSpan.FromHours(-1));
        GameServerClient client = await SignedUp(handler);
        _factory.Clock.Advance(TimeSpan.FromHours(1));

        return client;
    }

    [Fact]
    public async Task SignUp_Upgrade_Assign()
    {
        GameServerClient client = await SignedUp();
        GameView game = await client.Read();
        Guid buildingID = game.BuildingList.Single().ID;

        await client.Upgrade(buildingID);
        GameView after = await client.Assign(game.WorkerList.Single().ID, buildingID);

        Assert.Equal(buildingID, after.WorkerList.Single().BuildingID);
    }

    [Fact]
    public async Task Call_WithAnExpiredToken_RefreshesAndRetries()
    {
        GameServerClient client = await WithAnExpiredToken();
        string first = _secrets.ValueMap[Keys.RefreshToken];

        GameView game = await client.Read();

        Assert.Single(game.BuildingList);
        Assert.NotEqual(first, _secrets.ValueMap[Keys.RefreshToken]);
    }

    [Fact]
    public async Task Call_WhenRefreshIsRejected_SignsOut()
    {
        GameServerClient client = await WithAnExpiredToken();
        _secrets.ValueMap[Keys.RefreshToken] = "no-such-token";

        RemoteException exception = await Assert.ThrowsAsync<RemoteException>(() => client.Read());

        Assert.False(exception.IsUnreachable);
        Assert.False(_session.HasSession);
    }

    [Fact]
    public async Task Call_WhenTheRefreshCannotBeSent_IsUnreachable_AndKeepsTheSession()
    {
        GameServerClient client = await WithAnExpiredToken(new FailingHandler("/apps/idlegame/Auth/Refresh"));

        RemoteException exception = await Assert.ThrowsAsync<RemoteException>(() => client.Read());

        Assert.True(exception.IsUnreachable);
        Assert.True(_session.HasSession);
    }

    [Fact]
    public async Task Call_WhenTheRefreshAnswerIsNotOne_SaysSo()
    {
        GameServerClient client = await WithAnExpiredToken(new GarbledHandler("/apps/idlegame/Auth/Refresh"));

        await Assert.ThrowsAsync<RemoteException>(() => client.Read());
    }

    [Fact]
    public async Task SignOut_WhileTheTokenIsBeingRefreshed_StaysSignedOut()
    {
        HoldingHandler handler = new("/apps/idlegame/Auth/Refresh");
        GameServerClient client = await WithAnExpiredToken(handler);

        Task<GameView> read = client.Read();
        await handler.Arrived;
        await _session.SignOut();
        handler.Release();
        await Record.ExceptionAsync(() => Task.Run(async () => await read));

        Assert.False(_session.HasSession);
        Assert.DoesNotContain(Keys.RefreshToken, _secrets.ValueMap.Keys);
    }

    [Fact]
    public async Task Google_SignsTheOwnerIn_WithoutASetupKey()
    {
        _google.Email = GameApiFactory.OwnerEmail;
        GameServerClient client = await Client();

        Assert.True(await _session.SignInWithGoogle(cancellationToken: TestContext.Current.CancellationToken));

        Assert.Single((await client.Read()).BuildingList);
    }

    [Fact]
    public async Task Refusal_HasAMessage_AndIsNotUnreachable()
    {
        GameServerClient client = await SignedUp();
        GameView game = await client.Read();

        RemoteException exception = await Assert.ThrowsAsync<RemoteException>(() => client.Assign(game.WorkerList.Single().ID, game.BuildingList.Single().ID));

        Assert.Equal(("There is no free slot.", false), (exception.Message, exception.IsUnreachable));
    }

    [Fact]
    public async Task SignedOut_CannotRead()
    {
        GameServerClient client = await SignedUp();

        await _session.SignOut();

        await Assert.ThrowsAsync<RemoteException>(() => client.Read());
    }
}
