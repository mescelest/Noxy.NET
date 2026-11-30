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
        await _effects.Store(new(TableKindEnum.MediaFiles, WithYear), _dispatcher);

        await _effects.Restore(new ActionShellStarted(), _dispatcher);

        ActionTableLayoutRestored restored = Assert.Single(_dispatcher.Of<ActionTableLayoutRestored>());
        Assert.Equal(TableKindEnum.MediaFiles, restored.Table);
        Assert.Contains(MediaFileTableColumnEnum.Year, restored.Layout.ColumnList());
    }

    [Fact]
    public async Task Changed_IsStoredUnderTheKeyOfItsTable()
    {
        await _effects.Store(new(TableKindEnum.Queue, WithYear), _dispatcher);

        Assert.NotNull(await _storage.Get(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.Queue));
        Assert.Null(await _storage.Get(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.MediaFiles));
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
        await _storage.Set(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.MediaFiles, "not json");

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

        await _effects.Store(new(TableKindEnum.MediaFiles, WithYear), _dispatcher);

        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning && x.Message.Contains(nameof(IOException)));
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public async Task Reset_RemovesTheStoredKey()
    {
        await _effects.Store(new(TableKindEnum.MediaFiles, WithYear), _dispatcher);

        await _effects.Remove(new(TableKindEnum.MediaFiles), _dispatcher);

        Assert.Null(await _storage.Get(PresentationConstants.TableLayoutKeyPrefix + TableKindEnum.MediaFiles));
    }

    [Fact]
    public async Task AResetThatFails_DoesNotThrow_AndIsLoggedByTypeOnly()
    {
        _storage.Failure = new IOException("secret detail");

        await _effects.Remove(new(TableKindEnum.MediaFiles), _dispatcher);

        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning && x.Message.Contains(nameof(IOException)));
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
    }

    [Fact]
    public void LayoutOf_WithNothingInTheState_IsTheDefault()
    {
        Assert.Same(TableLayout.Default, new FeatureTableLayoutState().LayoutOf(TableKindEnum.MediaFiles));
    }

    [Fact]
    public void Changed_KeepsTheTablesIndependent()
    {
        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceChanged(new(), new(TableKindEnum.MediaFiles, WithYear));

        Assert.Contains(MediaFileTableColumnEnum.Year, state.LayoutOf(TableKindEnum.MediaFiles).ColumnList());
        Assert.Same(TableLayout.QueueDefault, state.LayoutOf(TableKindEnum.Queue));
    }

    [Fact]
    public void LayoutOf_WithNothingInTheState_IsTheDefaultOfThatKind()
    {
        Assert.Same(TableLayout.Default, new FeatureTableLayoutState().LayoutOf(TableKindEnum.MediaFiles));
        Assert.Same(TableLayout.QueueDefault, new FeatureTableLayoutState().LayoutOf(TableKindEnum.Queue));
    }

    [Fact]
    public void AWidthOfTheQueue_LeavesTheMediaFilesAlone_AndTheOtherWayRound()
    {
        TableLayout queueWide = TableLayout.QueueDefault.WithWidth(MediaFileTableColumnEnum.Artist, 300);
        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceChanged(new(), new(TableKindEnum.Queue, queueWide));

        Assert.Equal(300, state.LayoutOf(TableKindEnum.Queue).WidthOf(MediaFileTableColumnEnum.Artist));
        Assert.Same(TableLayout.Default, state.LayoutOf(TableKindEnum.MediaFiles));

        TableLayout filesWide = TableLayout.Default.WithWidth(MediaFileTableColumnEnum.Album, 400);
        state = FeatureTableLayoutReducers.ReduceChanged(state, new(TableKindEnum.MediaFiles, filesWide));

        Assert.Equal(400, state.LayoutOf(TableKindEnum.MediaFiles).WidthOf(MediaFileTableColumnEnum.Album));
        Assert.Equal(300, state.LayoutOf(TableKindEnum.Queue).WidthOf(MediaFileTableColumnEnum.Artist));
    }

    [Fact]
    public void ResettingTheQueue_BringsTheQueueDefaultBack()
    {
        FeatureTableLayoutState changed = FeatureTableLayoutReducers.ReduceChanged(new(), new(TableKindEnum.Queue, TableLayout.QueueDefault.WithWidth(MediaFileTableColumnEnum.Album, 500)));

        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceReset(changed, new(TableKindEnum.Queue));

        Assert.Same(TableLayout.QueueDefault, state.LayoutOf(TableKindEnum.Queue));
    }

    [Fact]
    public void Restored_SetsTheLayoutOfThatTable()
    {
        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceRestored(new(), new(TableKindEnum.Queue, WithYear));

        Assert.Contains(MediaFileTableColumnEnum.Year, state.LayoutOf(TableKindEnum.Queue).ColumnList());
        Assert.Same(TableLayout.Default, state.LayoutOf(TableKindEnum.MediaFiles));
    }

    [Fact]
    public void Reset_ReducesToTheDefault_AndLeavesTheOtherTable()
    {
        FeatureTableLayoutState changed = FeatureTableLayoutReducers.ReduceChanged(
            FeatureTableLayoutReducers.ReduceChanged(new(), new(TableKindEnum.MediaFiles, WithYear)),
            new(TableKindEnum.Queue, WithYear));

        FeatureTableLayoutState state = FeatureTableLayoutReducers.ReduceReset(changed, new(TableKindEnum.MediaFiles));

        Assert.Same(TableLayout.Default, state.LayoutOf(TableKindEnum.MediaFiles));
        Assert.Contains(MediaFileTableColumnEnum.Year, state.LayoutOf(TableKindEnum.Queue).ColumnList());
    }
}
