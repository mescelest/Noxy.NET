using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Features.Shell;
using Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FeatureTableLayoutTest
{
    private readonly FakeDevicePreferenceStorage _storage = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FakeLogger<FeatureTableLayoutEffects> _logger = new();
    private readonly FeatureTableLayoutEffects _effects;

    public FeatureTableLayoutTest()
    {
        _effects = new(_storage, _logger);
    }

    private static TableLayout WithYear => TableLayout.Default.WithShown(MediaFileTableColumnEnum.Year, true);

    [Fact]
    public async Task Changed_IsStored_AndRestoredOnStart()
    {
        await _effects.Store(new(TableKindEnum.Library, WithYear), _dispatcher);

        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        ActionTableLayoutRestored restored = Assert.Single(_dispatcher.Of<ActionTableLayoutRestored>());
        Assert.Equal(TableKindEnum.Library, restored.Table);
        Assert.Contains(MediaFileTableColumnEnum.Year, restored.Layout.ColumnList());
    }

    [Fact]
    public async Task Changed_IsStoredUnderTheKeyOfItsTable()
    {
        await _effects.Store(new(TableKindEnum.Playlist, WithYear), _dispatcher);

        Assert.NotNull(await _storage.Get(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.Playlist));
        Assert.Null(await _storage.Get(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.Library));
    }

    [Fact]
    public async Task AMissingStoredValue_DispatchesNothing()
    {
        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public async Task AnUnreadableStoredValue_DispatchesNothing()
    {
        await _storage.Set(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.Library, "not json");

        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public async Task ARestoreThatFails_DispatchesNothing_AndIsLoggedByTypeOnly()
    {
        _storage.Failure = new InvalidOperationException("secret detail");

        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        Assert.Empty(_dispatcher.ActionList);
        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning && x.Message.Contains(nameof(InvalidOperationException)));
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
    }

    [Fact]
    public async Task AStoreThatFails_DoesNotThrow_AndIsLoggedByTypeOnly()
    {
        _storage.Failure = new IOException("secret detail");

        await _effects.Store(new(TableKindEnum.Library, WithYear), _dispatcher);

        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning && x.Message.Contains(nameof(IOException)));
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public async Task Reset_RemovesTheStoredKey()
    {
        await _effects.Store(new(TableKindEnum.Library, WithYear), _dispatcher);

        await _effects.Remove(new(TableKindEnum.Library), _dispatcher);

        Assert.Null(await _storage.Get(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.Library));
    }

    [Fact]
    public async Task AResetThatFails_DoesNotThrow_AndIsLoggedByTypeOnly()
    {
        _storage.Failure = new IOException("secret detail");

        await _effects.Remove(new(TableKindEnum.Library), _dispatcher);

        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning && x.Message.Contains(nameof(IOException)));
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
    }

    [Fact]
    public void LayoutOf_WithNothingInTheState_IsTheDefault()
    {
        Assert.Same(TableLayout.Default, new FeatureTableLayoutState().LayoutOf(TableKindEnum.Library));
    }

    [Fact]
    public void Changed_KeepsTheTablesIndependent()
    {
        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceChanged(new(), new(TableKindEnum.Library, WithYear));

        Assert.Contains(MediaFileTableColumnEnum.Year, state.LayoutOf(TableKindEnum.Library).ColumnList());
        Assert.Same(TableLayout.Default, state.LayoutOf(TableKindEnum.Playlist));
    }

    [Fact]
    public void Restored_SetsTheLayoutOfThatTable()
    {
        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceRestored(new(), new(TableKindEnum.Playlist, WithYear));

        Assert.Contains(MediaFileTableColumnEnum.Year, state.LayoutOf(TableKindEnum.Playlist).ColumnList());
        Assert.Same(TableLayout.Default, state.LayoutOf(TableKindEnum.Library));
    }

    [Fact]
    public void Reset_ReducesToTheDefault_AndLeavesTheOtherTable()
    {
        FeatureTableLayoutState changed = FeatureTableLayoutReducers.ReduceChanged(
            FeatureTableLayoutReducers.ReduceChanged(new(), new(TableKindEnum.Library, WithYear)),
            new(TableKindEnum.Playlist, WithYear));

        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceReset(changed, new(TableKindEnum.Library));

        Assert.Same(TableLayout.Default, state.LayoutOf(TableKindEnum.Library));
        Assert.Contains(MediaFileTableColumnEnum.Year, state.LayoutOf(TableKindEnum.Playlist).ColumnList());
    }
}
