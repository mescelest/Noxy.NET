using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

public static class PublicationReducers
{
    // Another account, or none, sees other things. The account is also read again while nothing about it changes, and that keeps everything.
    [ReducerMethod]
    public static PublicationState ReduceAccountLoaded(PublicationState state, AccountLoadedAction action)
    {
        (string, string?)? account = action.Data is { IsSignedIn: true } data ? (data.Address, data.Email) : null;

        return state.Account == account ? state : new() { Account = account, Problem = state.Problem };
    }

    [ReducerMethod]
    public static PublicationState ReduceChecked(PublicationState state, PublicationCheckedAction action)
    {
        return state with
        {
            InfoByID = state.InfoByID.RemoveRange(action.AskedIDList).SetItems(action.List.Select(x => KeyValuePair.Create(x.ID, x))),
            CheckedIDSet = state.CheckedIDSet.Union(action.AskedIDList)
        };
    }

    // What went wrong with another publication says nothing about the one now opened.
    [ReducerMethod(typeof(OpenPublicationAction))]
    public static PublicationState ReduceOpen(PublicationState state) => state with { Problem = null };

    [ReducerMethod(typeof(PublishDialogAction))]
    public static PublicationState ReducePublishDialog(PublicationState state) => state with { Problem = null, IsPublished = false };

    [ReducerMethod]
    public static PublicationState ReducePublisherName(PublicationState state, PublisherNameLoadedAction action) => state with { PublisherName = action.Name, IsPublisherNameKnown = true };

    [ReducerMethod(typeof(PublishAction))]
    public static PublicationState ReducePublish(PublicationState state) => Busy(state) with { IsPublished = false };

    [ReducerMethod(typeof(SubscribeAction))]
    public static PublicationState ReduceSubscribe(PublicationState state) => Busy(state);

    [ReducerMethod(typeof(UpdatePreviewAction))]
    public static PublicationState ReducePreview(PublicationState state) => Busy(state) with { Preview = null };

    [ReducerMethod(typeof(UnpublishAction))]
    public static PublicationState ReduceUnpublish(PublicationState state) => Busy(state);

    [ReducerMethod]
    public static PublicationState ReducePublished(PublicationState state, PublishedAction action)
    {
        return state with { IsBusy = false, IsPublished = true, InfoByID = state.InfoByID.SetItem(action.Info.ID, action.Info), CheckedIDSet = state.CheckedIDSet.Add(action.Info.ID) };
    }

    [ReducerMethod(typeof(SubscribedAction))]
    public static PublicationState ReduceSubscribed(PublicationState state) => state with { IsBusy = false };

    [ReducerMethod]
    public static PublicationState ReducePreviewed(PublicationState state, UpdatePreviewedAction action) => state with { IsBusy = false, Preview = action.Preview };

    [ReducerMethod(typeof(UpdateDismissAction))]
    public static PublicationState ReduceDismiss(PublicationState state) => state with { Preview = null };

    [ReducerMethod(typeof(UpdateAcceptedAction))]
    public static PublicationState ReduceAccepted(PublicationState state) => state with { Preview = null };

    [ReducerMethod]
    public static PublicationState ReduceUnpublished(PublicationState state, UnpublishedAction action)
    {
        if (!state.InfoByID.TryGetValue(action.PublicationID, out PublicationInfo? info)) return state with { IsBusy = false };

        return state with { IsBusy = false, InfoByID = state.InfoByID.SetItem(action.PublicationID, info with { IsWithdrawn = true }) };
    }

    [ReducerMethod]
    public static PublicationState ReduceFailed(PublicationState state, PublicationFailedAction action) => state with { IsBusy = false, Problem = action.Message };

    private static PublicationState Busy(PublicationState state) => state with { IsBusy = true, Problem = null };
}
