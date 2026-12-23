using Noxy.NET.IdleGame.Presentation.Features.Game;

namespace Noxy.NET.Test.IdleGame;

public class GameEffectsTest
{
    private readonly FakeGameServer _server = new();
    private readonly FakeDispatcher _dispatcher = new();

    private readonly FakeSession _session = new();
    private readonly GameEffects _effects;

    public GameEffectsTest() => _effects = new(_server, _session, TimeProvider.System);

    [Fact]
    public async Task Load_ReceivesTheGame()
    {
        await _effects.HandleLoad(new(), _dispatcher);

        Assert.Same(_server.View, Assert.IsType<GameReceivedAction>(Assert.Single(_dispatcher.DispatchedList)).Game);
    }

    [Fact]
    public async Task Refused_ReloadsTheGame_AndThenSaysWhy()
    {
        _server.ChangeFailure = new("No.", false);

        await _effects.HandleUpgrade(new(Guid.NewGuid()), _dispatcher);

        Assert.IsType<GameReceivedAction>(_dispatcher.DispatchedList[0]);
        Assert.Equal(new GameFailedAction("No.", false), _dispatcher.DispatchedList[1]);
    }

    [Fact]
    public async Task Unreachable_DoesNotReload()
    {
        _server.ReadFailure = new("Gone.", true);

        await _effects.HandleLoad(new(), _dispatcher);

        Assert.Equal([new GameFailedAction("Gone.", true)], _dispatcher.DispatchedList);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnswerForAnEarlierSession_IsDropped(bool anotherSignsIn)
    {
        _server.Meanwhile = () =>
        {
            _ = _session.SignOut();
            if (anotherSignsIn) _session.Restore();
        };

        await _effects.HandleLoad(new(), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList);
    }

    // A session restored while offline says so while the first call is under way.
    [Fact]
    public async Task AnswerArrivingAsTheSessionIsRestored_IsKept()
    {
        _server.Meanwhile = _session.Restore;

        await _effects.HandleLoad(new(), _dispatcher);

        Assert.IsType<GameReceivedAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Fact]
    public async Task ReadThatFails_WithAnAnswer_IsGoneAfterTheNextGoodRead()
    {
        _server.ReadFailure = new("The server answered 502.", false);
        await _effects.HandleLoad(new(), _dispatcher);
        GameState state = GameReducers.Reduce(new GameState(), (GameFailedAction)_dispatcher.DispatchedList[0]);

        Assert.True(state.IsReadFailure);
        state = GameReducers.Reduce(state, new GameReceivedAction(_server.View, DateTime.UtcNow));

        Assert.Null(state.Error);
    }

    [Fact]
    public void Refusal_StaysAfterAGoodRead()
    {
        GameState state = GameReducers.Reduce(new GameState(), new GameFailedAction("No.", false));

        state = GameReducers.Reduce(state, new GameReceivedAction(_server.View, DateTime.UtcNow));

        Assert.Equal("No.", state.Error);
    }

    [Fact]
    public void Failure_KeepsTheLastGame()
    {
        GameState state = GameReducers.Reduce(new GameState(), new GameReceivedAction(_server.View, DateTime.UtcNow));

        state = GameReducers.Reduce(state, new GameFailedAction("Gone.", true));

        Assert.Same(_server.View, state.Game);
        Assert.Equal((true, "Gone."), (state.IsReadFailure, state.Error));
    }

    [Fact]
    public void SigningOut_ClearsTheGame()
    {
        GameState state = GameReducers.Reduce(new GameState(), new GameReceivedAction(_server.View, DateTime.UtcNow));

        state = GameReducers.Reduce(state, new GameClearAction());

        Assert.Null(state.Game);
    }
}
