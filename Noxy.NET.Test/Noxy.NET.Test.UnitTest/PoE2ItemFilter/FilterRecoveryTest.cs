using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class FilterRecoveryTest
{
    private readonly FakeFilterStore _store = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FilterRecoveryEffects _effects;

    public FilterRecoveryTest()
    {
        _effects = new(_store);
    }

    private static RecoveryCopy CopyOf(string name) => new(new Filter { Name = name }, DateTimeOffset.UtcNow);

    #region -- State --

    [Fact]
    public void Found_SetsTheOffer_AndRestoreOrDiscardClearsIt()
    {
        RecoveryCopy copy = CopyOf("A");
        FilterRecoveryState found = FilterRecoveryReducers.ReduceFound(new(), new(copy));

        Assert.Same(copy, found.Offer);
        Assert.Null(FilterRecoveryReducers.ReduceRestore(found, new(copy)).Offer);
        Assert.Null(FilterRecoveryReducers.ReduceDiscard(found, new()).Offer);
    }

    #endregion -- State --

    #region -- Effects --

    [Fact]
    public async Task Check_CopyExists_DispatchesFound()
    {
        RecoveryCopy copy = CopyOf("A");
        _store.Copy = copy;

        await _effects.HandleCheck(new(), _dispatcher);

        Assert.Same(copy, Assert.IsType<RecoveryFoundAction>(Assert.Single(_dispatcher.DispatchedList)).Copy);
    }

    [Fact]
    public async Task Check_NoCopy_DispatchesNothing()
    {
        await _effects.HandleCheck(new(), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList);
    }

    [Fact]
    public async Task Restore_ReplacesTheFilter_AndDeletesTheCopy()
    {
        RecoveryCopy copy = CopyOf("A");
        _store.Copy = copy;

        await _effects.HandleRestore(new(copy), _dispatcher);

        Assert.Same(copy.Filter, Assert.IsType<FilterFeatureReducers.ImportFilterSuccessAction>(Assert.Single(_dispatcher.DispatchedList)).RootFilter);
        Assert.Equal(1, _store.DeleteCount);
        Assert.Null(_store.Copy);
    }

    [Fact]
    public async Task Discard_DeletesTheCopy_AndChangesNoFilter()
    {
        _store.Copy = CopyOf("A");

        await _effects.HandleDiscard(new(), _dispatcher);

        Assert.Equal(1, _store.DeleteCount);
        Assert.Empty(_dispatcher.DispatchedList);
    }

    #endregion -- Effects --

    #region -- Watcher --

    private (FilterRecoveryWatcher Watcher, FakeState<FilterFeatureState> State, FakeState<FilterRecoveryState> Recovery, FakeTimeProvider Time) MakeWatcher(RecoveryCopy? offer = null)
    {
        FakeState<FilterFeatureState> state = new(new());
        FakeState<FilterRecoveryState> recovery = new(new() { Offer = offer });
        FakeTimeProvider time = new();
        FilterRecoveryWatcher watcher = new(_store, state, recovery, time);
        watcher.Start();

        return (watcher, state, recovery, time);
    }

    [Fact]
    public void Watcher_FilterChanges_WritesTheLatestAfterASecond()
    {
        (FilterRecoveryWatcher watcher, FakeState<FilterFeatureState> state, _, FakeTimeProvider time) = MakeWatcher();
        using (watcher)
        {
            Filter changed = state.Value.Filter with { Name = "Changed" };

            state.Set(state.Value with { Filter = changed });
            time.Advance(TimeSpan.FromSeconds(1));

            Assert.Same(changed, Assert.Single(_store.WrittenList));
        }
    }

    [Fact]
    public void Watcher_StateChangesWithoutANewFilter_WritesNothing()
    {
        (FilterRecoveryWatcher watcher, FakeState<FilterFeatureState> state, _, FakeTimeProvider time) = MakeWatcher();
        using (watcher)
        {
            state.Set(state.Value with { IsLoading = true });
            time.Advance(TimeSpan.FromSeconds(2));

            Assert.Empty(_store.WrittenList);
        }
    }

    [Fact]
    public void Watcher_OfferPending_NeverOverwritesTheOfferedCopy()
    {
        (FilterRecoveryWatcher watcher, FakeState<FilterFeatureState> state, _, FakeTimeProvider time) = MakeWatcher(CopyOf("Offered"));
        using (watcher)
        {
            state.Set(state.Value with { Filter = state.Value.Filter with { Name = "Empty default" } });
            time.Advance(TimeSpan.FromSeconds(2));

            Assert.Empty(_store.WrittenList);
        }
    }

    [Fact]
    public void Watcher_EditsMadeWhileTheOfferShowed_AreWrittenOnceTheOfferIsGone()
    {
        (FilterRecoveryWatcher watcher, FakeState<FilterFeatureState> state, FakeState<FilterRecoveryState> recovery, FakeTimeProvider time) = MakeWatcher(CopyOf("Offered"));
        using (watcher)
        {
            Filter edited = state.Value.Filter with { Name = "Edited meanwhile" };
            state.Set(state.Value with { Filter = edited });
            time.Advance(TimeSpan.FromSeconds(2));
            Assert.Empty(_store.WrittenList);

            recovery.Set(new() { Offer = null });
            time.Advance(TimeSpan.FromSeconds(1));

            Assert.Same(edited, Assert.Single(_store.WrittenList));
        }
    }

    [Fact]
    public void Watcher_OfferGoesWithoutAnyEdit_WritesNothing()
    {
        (FilterRecoveryWatcher watcher, _, FakeState<FilterRecoveryState> recovery, FakeTimeProvider time) = MakeWatcher(CopyOf("Offered"));
        using (watcher)
        {
            recovery.Set(new() { Offer = null });
            time.Advance(TimeSpan.FromSeconds(2));

            Assert.Empty(_store.WrittenList);
        }
    }

    #endregion -- Watcher --
}
