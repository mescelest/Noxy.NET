using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class SyncEffectsTest
{
    private static readonly MergeStamp First = new(new(LibraryItemKindEnum.Block, Guid.NewGuid()), "a", "b");
    private static readonly MergeStamp Second = new(new(LibraryItemKindEnum.Block, Guid.NewGuid()), "c", "d");

    private readonly FakeAccountSession _sync = new(new());
    private readonly FakeState<SyncState> _state = new(new());
    private readonly FakeState<LibraryState> _library = new(new() { IsLoading = false });
    private readonly FakeDispatcher _dispatcher = new();

    private static MergeConflict Conflict(MergeStamp stamp) => new(stamp, MergeConflictEnum.BothChanged, "Block", true, [], [], []);

    private static SyncState Asking(params MergeStamp[] stampList) => SyncReducers.ReduceConflictsFound(new(), new([.. stampList.Select(Conflict)]));

    private SyncEffects Effects() => new(_sync, _sync, _state, _library);

    [Fact]
    public void Choosing_AllOfThem_IsAllAnswered()
    {
        SyncState one = SyncReducers.ReduceChoose(Asking(First, Second), new(First, MergeChoiceEnum.Mine));
        SyncState both = SyncReducers.ReduceChoose(one, new(Second, MergeChoiceEnum.Theirs));

        Assert.False(one.IsAllAnswered);
        Assert.True(both.IsAllAnswered);
        Assert.False(new SyncState().IsAllAnswered);
    }

    [Fact]
    public void NewConflicts_DropChoicesForGoneStamps()
    {
        SyncState chosen = SyncReducers.ReduceChoose(SyncReducers.ReduceChoose(Asking(First, Second), new(First, MergeChoiceEnum.Mine)), new(Second, MergeChoiceEnum.Theirs));

        SyncState next = SyncReducers.ReduceConflictsFound(chosen, new([Conflict(Second)]));

        Assert.Equal([Second], next.ChoiceMap.Keys);
    }

    [Fact]
    public async Task Apply_FlushesThenAnswersThenLoads()
    {
        _state.Set(SyncReducers.ReduceChoose(Asking(First), new(First, MergeChoiceEnum.Both)));

        await Effects().HandleApply(new(), _dispatcher);

        Assert.Equal(["Flush", "Answer Both"], _sync.CallList);
        Assert.IsType<LibraryLoadAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Fact]
    public async Task Retry_WithNothingUnsent_DoesNothing()
    {
        await Effects().HandleRetry(new(), _dispatcher);

        Assert.Empty(_sync.CallList);
        Assert.Empty(_dispatcher.DispatchedList);
    }

    [Fact]
    public async Task Retry_WithConflictsOpen_DoesNothing()
    {
        _sync.IsUnsent = true;
        _state.Set(Asking(First));

        await Effects().HandleRetry(new(), _dispatcher);

        Assert.Empty(_sync.CallList);
    }

    [Fact]
    public async Task Retry_WhileTheLibraryIsRead_DoesNothing()
    {
        _sync.IsUnsent = true;
        _library.Set(new());

        await Effects().HandleRetry(new(), _dispatcher);

        Assert.Empty(_sync.CallList);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task Retry_LoadsOnlyWhenTheServerMoved(bool isMoved, int loads)
    {
        _sync.IsUnsent = true;
        _sync.IsMoved = isMoved;

        await Effects().HandleRetry(new(), _dispatcher);

        Assert.Equal(["Flush", "Retry"], _sync.CallList);
        Assert.Equal(loads, _dispatcher.DispatchedList.Count);
    }
}
