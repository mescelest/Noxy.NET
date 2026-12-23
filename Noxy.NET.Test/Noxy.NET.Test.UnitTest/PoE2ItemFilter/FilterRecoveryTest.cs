using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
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
        _effects = new(_store, _libraryStore);
    }

    private static RecoveryCopy CopyOf(string name) => new(new Library().WithFilter(new Filter { Name = name }), DateTimeOffset.UtcNow);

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
    public async Task Check_NoCopy_LoadsTheLibrary()
    {
        await _effects.HandleCheck(new(), _dispatcher);

        Assert.IsType<LibraryLoadAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Fact]
    public async Task Restore_WritesTheCopy_DeletesIt_AndLoads()
    {
        RecoveryCopy copy = CopyOf("A");
        _store.Copy = copy;

        await _effects.HandleRestore(new(copy), _dispatcher);

        Assert.Same(copy.Library, Assert.Single(_libraryStore.WrittenList));
        Assert.IsType<LibraryLoadAction>(Assert.Single(_dispatcher.DispatchedList));
        Assert.Equal(1, _store.DeleteCount);
        Assert.Null(_store.Copy);
    }

    [Fact]
    public async Task Restore_ThatCannotBeWritten_KeepsTheCopy_AndStillLoads()
    {
        RecoveryCopy copy = CopyOf("A");
        _store.Copy = copy;
        _libraryStore.WriteFailure = new IOException("locked");

        await _effects.HandleRestore(new(copy), _dispatcher);

        Assert.Same(copy, _store.Copy);
        Assert.IsType<LibraryLoadAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Fact]
    public async Task Discard_DeletesTheCopy_AndLoads()
    {
        _store.Copy = CopyOf("A");

        await _effects.HandleDiscard(new(), _dispatcher);

        Assert.Equal(1, _store.DeleteCount);
        Assert.Empty(_libraryStore.WrittenList);
        Assert.IsType<LibraryLoadAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    #endregion -- Effects --

    #region -- Watcher --

    private readonly FakeLibraryStore _libraryStore = new();

    private (LibraryWatcher Watcher, FakeState<LibraryState> State, FakeState<FilterRecoveryState> Recovery, FakeTimeProvider Time) MakeWatcher(RecoveryCopy? offer = null)
    {
        FakeState<LibraryState> state = new(new() { IsLoading = false });
        FakeState<FilterRecoveryState> recovery = new(new() { Offer = offer });
        FakeTimeProvider time = new();
        LibraryWatcher watcher = new(_store, _libraryStore, state, recovery, time);
        watcher.Start();

        return (watcher, state, recovery, time);
    }

    private static Library Changed(LibraryState state) => state.Library.WithFilter(state.OpenFilterID!.Value, f => f with { Name = "Changed" });

    [Fact]
    public void Watcher_LibraryChanges_WritesTheRecoveryCopyAfterASecond_AndTheLibraryAfterThree()
    {
        (LibraryWatcher watcher, FakeState<LibraryState> state, _, FakeTimeProvider time) = MakeWatcher();
        using (watcher)
        {
            Library changed = Changed(state.Value);

            state.Set(state.Value.WithLibrary(changed));
            time.Advance(TimeSpan.FromSeconds(1));
            Assert.Same(changed, Assert.Single(_store.WrittenList));
            Assert.Empty(_libraryStore.WrittenList);

            time.Advance(TimeSpan.FromSeconds(2));
            Assert.Same(changed, Assert.Single(_libraryStore.WrittenList));
            Assert.Equal(1, _store.DeleteCount); // the library holds it now, so the copy is not needed
        }
    }

    [Fact]
    public void Watcher_StateChangesWithoutANewLibrary_WritesNothing()
    {
        (LibraryWatcher watcher, FakeState<LibraryState> state, _, FakeTimeProvider time) = MakeWatcher();
        using (watcher)
        {
            state.Set(state.Value with { });
            time.Advance(TimeSpan.FromSeconds(5));

            Assert.Empty(_store.WrittenList);
            Assert.Empty(_libraryStore.WrittenList);
        }
    }

    [Fact]
    public void Watcher_WhileTheSavedLibraryIsRead_WritesNothing()
    {
        FakeState<LibraryState> state = new(new());
        using LibraryWatcher watcher = new(_store, _libraryStore, state, new FakeState<FilterRecoveryState>(new()), new FakeTimeProvider());
        watcher.Start();

        state.Set(state.Value.WithLibrary(Changed(state.Value)));

        Assert.Empty(_store.WrittenList);
        Assert.Empty(_libraryStore.WrittenList);
    }

    [Fact]
    public void Watcher_OfferPending_NeverOverwritesTheOfferedCopy()
    {
        (LibraryWatcher watcher, FakeState<LibraryState> state, _, FakeTimeProvider time) = MakeWatcher(CopyOf("Offered"));
        using (watcher)
        {
            state.Set(state.Value.WithLibrary(Changed(state.Value)));
            time.Advance(TimeSpan.FromSeconds(5));

            Assert.Empty(_store.WrittenList);
            Assert.Empty(_libraryStore.WrittenList);
        }
    }

    [Fact]
    public void Watcher_EditsMadeWhileTheOfferShowed_AreWrittenOnceTheOfferIsGone()
    {
        (LibraryWatcher watcher, FakeState<LibraryState> state, FakeState<FilterRecoveryState> recovery, FakeTimeProvider time) = MakeWatcher(CopyOf("Offered"));
        using (watcher)
        {
            Library edited = Changed(state.Value);
            state.Set(state.Value.WithLibrary(edited));
            time.Advance(TimeSpan.FromSeconds(5));
            Assert.Empty(_store.WrittenList);

            recovery.Set(new() { Offer = null });
            time.Advance(TimeSpan.FromSeconds(3));

            Assert.Same(edited, Assert.Single(_store.WrittenList));
            Assert.Same(edited, Assert.Single(_libraryStore.WrittenList));
        }
    }

    [Fact]
    public void Watcher_OfferGoesWithoutAnyEdit_WritesNothing()
    {
        (LibraryWatcher watcher, _, FakeState<FilterRecoveryState> recovery, FakeTimeProvider time) = MakeWatcher(CopyOf("Offered"));
        using (watcher)
        {
            recovery.Set(new() { Offer = null });
            time.Advance(TimeSpan.FromSeconds(5));

            Assert.Empty(_store.WrittenList);
        }
    }

    [Fact]
    public void Watcher_Disposed_WritesWhatWasStillWaiting()
    {
        (LibraryWatcher watcher, FakeState<LibraryState> state, _, _) = MakeWatcher();
        Library changed = Changed(state.Value);

        state.Set(state.Value.WithLibrary(changed));
        watcher.Dispose();

        Assert.Same(changed, Assert.Single(_libraryStore.WrittenList));
    }

    #endregion -- Watcher --
}
