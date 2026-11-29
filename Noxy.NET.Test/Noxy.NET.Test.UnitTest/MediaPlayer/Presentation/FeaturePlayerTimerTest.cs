using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Features.PlayerTimer;
using Noxy.NET.MediaPlayer.Presentation.Features.Shell;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FeaturePlayerTimerTest
{
    private readonly FakeDevicePreferenceStorage _storage = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FakeLogger<FeaturePlayerTimerEffects> _logger = new();
    private readonly FeaturePlayerTimerEffects _effects;

    public FeaturePlayerTimerTest()
    {
        _effects = new(_storage, _logger);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ModeSet_IsStored_AndRestoredOnStart(bool showRemaining)
    {
        await _effects.Store(new(showRemaining), _dispatcher);

        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        Assert.Equal(showRemaining, Assert.Single(_dispatcher.Of<ActionPlayerTimerModeRestored>()).ShowRemaining);
    }

    [Fact]
    public async Task AMissingStoredValue_RestoresTheTimePlayed()
    {
        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        Assert.False(Assert.Single(_dispatcher.Of<ActionPlayerTimerModeRestored>()).ShowRemaining);
    }

    [Theory]
    [InlineData("")]
    [InlineData("maybe")]
    [InlineData("0")]
    public async Task AnUnreadableStoredValue_RestoresTheTimePlayed(string stored)
    {
        await _storage.Set(PresentationConstants.TimerShowRemainingKey, stored);

        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        Assert.False(Assert.Single(_dispatcher.Of<ActionPlayerTimerModeRestored>()).ShowRemaining);
    }

    [Fact]
    public async Task ARestoreThatFails_RestoresTheTimePlayed_AndIsLoggedByTypeOnly()
    {
        _storage.Failure = new InvalidOperationException("secret detail");

        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        Assert.False(Assert.Single(_dispatcher.Of<ActionPlayerTimerModeRestored>()).ShowRemaining);
        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning && x.Message.Contains(nameof(InvalidOperationException)));
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
    }

    [Fact]
    public async Task AStoreThatFails_DoesNotThrow_AndIsLoggedByTypeOnly()
    {
        _storage.Failure = new IOException("secret detail");

        await _effects.Store(new(true), _dispatcher);

        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning && x.Message.Contains(nameof(IOException)));
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public void TheTimePlayed_IsTheFirstValue()
    {
        Assert.False(new FeaturePlayerTimerState().ShowRemaining);
    }

    [Fact]
    public void ModeSet_AndModeRestored_SetTheState()
    {
        Assert.True(FeaturePlayerTimerReducers.ReduceSet(new(), new(true)).ShowRemaining);
        Assert.False(FeaturePlayerTimerReducers.ReduceSet(new() { ShowRemaining = true }, new(false)).ShowRemaining);
        Assert.True(FeaturePlayerTimerReducers.ReduceRestored(new(), new(true)).ShowRemaining);
        Assert.False(FeaturePlayerTimerReducers.ReduceRestored(new() { ShowRemaining = true }, new(false)).ShowRemaining);
    }
}
