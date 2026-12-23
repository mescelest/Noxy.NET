using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Reading the library, during which nothing can be edited.
public class LibraryLoadTest
{
    private readonly FakeLibraryStore _store = new();
    private readonly FakeAccountSession _flush = new(new());
    private readonly FakeDispatcher _dispatcher = new();

    [Fact]
    public async Task WhatIsWaitingIsWritten_BeforeTheLibraryIsRead()
    {
        List<string> atRead = [];
        _store.Reading = () => atRead.AddRange(_flush.CallList);

        await new LibraryEffects(_store, _flush).HandleLoad(new(), _dispatcher);

        Assert.Equal(["Flush"], atRead);
    }

    [Fact]
    public async Task ALibraryThatCannotBeRead_KeepsEditingClosed_UntilItIsReadAgain()
    {
        _store.ReadFailure = new IOException("locked");

        await new LibraryEffects(_store, _flush).HandleLoad(new(), _dispatcher);

        LibraryLoadFailedAction failed = Assert.IsType<LibraryLoadFailedAction>(Assert.Single(_dispatcher.DispatchedList));
        LibraryState state = LibraryReducers.ReduceLoadFailed(new(), failed);
        Assert.True(state.IsLoading);
        Assert.Contains("locked", state.LoadProblem);
        Assert.Null(LibraryReducers.ReduceLoad(state).LoadProblem);
    }
}
