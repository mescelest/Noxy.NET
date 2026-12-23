using Fluxor;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

public static class PublicationSearchReducers
{
    // Another account, or none, sees other things. The number goes on, so an answer still on its way to the one that left is dropped.
    [ReducerMethod]
    public static PublicationSearchState ReduceAccountLoaded(PublicationSearchState state, AccountLoadedAction action)
    {
        (string, string?)? account = action.Data is { IsSignedIn: true } data ? (data.Address, data.Email) : null;

        return state.Account == account ? state : new() { Account = account, RequestNumber = state.RequestNumber + 1 };
    }

    [ReducerMethod]
    public static PublicationSearchState ReduceSearch(PublicationSearchState state, SearchAction action)
    {
        return state with { Search = action.Search, IsSearching = true, Problem = null, RequestNumber = state.RequestNumber + 1 };
    }

    [ReducerMethod]
    public static PublicationSearchState ReduceSearched(PublicationSearchState state, SearchedAction action)
    {
        if (action.Number != state.RequestNumber) return state;

        // Something published between two pages moves what was already shown onto the next one.
        HashSet<Guid> shown = state.Search.Page == 0 ? [] : [.. state.List.Select(x => x.ID)];
        return state with
        {
            List = (state.Search.Page == 0 ? [] : state.List).AddRange(action.Result.List.Where(x => !shown.Contains(x.ID))),
            HasMore = action.Result.HasMore,
            IsSearching = false
        };
    }

    [ReducerMethod]
    public static PublicationSearchState ReduceSearchFailed(PublicationSearchState state, SearchFailedAction action)
    {
        if (action.Number != state.RequestNumber) return state;

        // What was found for another question is not shown as the answer to this one.
        return state.Search.Page == 0
            ? state with { List = [], HasMore = false, IsSearching = false, Problem = action.Message }
            : state with { Search = state.Search with { Page = state.Search.Page - 1 }, IsSearching = false, Problem = action.Message };
    }

    [ReducerMethod]
    public static PublicationSearchState ReduceOpen(PublicationSearchState state, OpenPublicationAction action)
    {
        return state with { OpeningID = action.ID, Opened = null, Restore = null, Problem = null };
    }

    [ReducerMethod]
    public static PublicationSearchState ReduceOpened(PublicationSearchState state, PublicationOpenedAction action)
    {
        return state.OpeningID == action.Opened.Info.ID ? state with { Opened = action.Opened } : state;
    }

    [ReducerMethod]
    public static PublicationSearchState ReduceOpenFailed(PublicationSearchState state, OpenFailedAction action)
    {
        return state.OpeningID == action.ID ? state with { OpeningID = null, Problem = action.Message } : state;
    }

    [ReducerMethod(typeof(ClosePublicationAction))]
    public static PublicationSearchState ReduceClose(PublicationSearchState state) => state with { OpeningID = null, Opened = null, Restore = null, Problem = null };

    [ReducerMethod]
    public static PublicationSearchState ReduceRestorePreviewed(PublicationSearchState state, RestorePreviewedAction action)
    {
        return state.Opened?.Package.PublicationID == action.Preview.Package.PublicationID ? state with { Restore = action.Preview } : state;
    }

    // Accepting leaves the preview: the effect reads it, and it goes when the items are back.
    [ReducerMethod(typeof(DismissRestoreAction))]
    public static PublicationSearchState ReduceDismissRestore(PublicationSearchState state) => state with { Restore = null };

    [ReducerMethod(typeof(RestoredAction))]
    public static PublicationSearchState ReduceRestored(PublicationSearchState state) => state with { Restore = null };
}
