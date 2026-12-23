using System.Collections.Immutable;
using Fluxor;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;

public static class SyncReducers
{
    // A choice stands only while the very thing it was made about is still asked.
    [ReducerMethod]
    public static SyncState ReduceConflictsFound(SyncState state, SyncConflictsFoundAction action)
    {
        return state with
        {
            ConflictList = action.ConflictList,
            ChoiceMap = state.ChoiceMap.Where(x => action.ConflictList.Any(y => y.Stamp == x.Key)).ToImmutableDictionary()
        };
    }

    [ReducerMethod]
    public static SyncState ReduceChoose(SyncState state, SyncChooseAction action) => state with { ChoiceMap = state.ChoiceMap.SetItem(action.Stamp, action.Choice) };

    // Without a linked account there is nothing to merge with.
    [ReducerMethod]
    public static SyncState ReduceAccountLoaded(SyncState state, AccountLoadedAction action) => action.Data is { IsSignedIn: true, IsLinked: true } ? state : new();
}
