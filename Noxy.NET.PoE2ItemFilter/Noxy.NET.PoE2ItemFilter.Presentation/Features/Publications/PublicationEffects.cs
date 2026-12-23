using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

// Talks to the server about publications. What changes in the library is the reducers' doing.
public class PublicationEffects(IPublicationRemote remote, IPackageCodec codec, IAccountStorage account, IState<LibraryState> libraryState, IState<PublicationState> publicationState, IToastService toasts)
{
    private Library Library => libraryState.Value.Library;

    private (string, string?)? _checkedAccount;

    [EffectMethod(typeof(LibraryLoadedAction))]
    public Task HandleLibraryLoaded(IDispatcher dispatcher)
    {
        dispatcher.Dispatch(new PublicationCheckAction());
        return Task.CompletedTask;
    }

    // Asks again for another account only: the same one is also read again on every sync that fails.
    [EffectMethod]
    public Task HandleAccountLoaded(AccountLoadedAction action, IDispatcher dispatcher)
    {
        (string, string?)? signedIn = action.Data is { IsSignedIn: true } data ? (data.Address, data.Email) : null;
        if (signedIn == _checkedAccount) return Task.CompletedTask;

        _checkedAccount = signedIn;
        if (signedIn is not null) dispatcher.Dispatch(new PublicationCheckAction());
        return Task.CompletedTask;
    }

    [EffectMethod]
    public async Task HandleCheck(PublicationCheckAction action, IDispatcher dispatcher)
    {
        List<Guid> idList = [.. Library.LinkList.Select(x => x.PublicationID).Distinct()];
        if (idList.Count == 0 || await account.Read() is not { IsSignedIn: true }) return;

        try
        {
            dispatcher.Dispatch(new PublicationCheckedAction(idList, await remote.ReadPublicationList(idList)));
        }
        catch (RemoteException)
        {
            // Not known now: nothing is marked as gone because the server is.
        }
    }

    [EffectMethod]
    public Task HandlePublishDialog(PublishDialogAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () => dispatcher.Dispatch(new PublisherNameLoadedAction(await remote.GetPublisherName())));
    }

    [EffectMethod]
    public Task HandlePublish(PublishAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            Library library = Library;
            if (library.IsReadOnly(action.Kind, action.ID))
            {
                Fail(dispatcher, PresentationTexts.ForkItBeforePublishingIt);
                return;
            }

            LibraryClosureResult closure = library.ClosureOf(action.Kind, action.ID);
            if (closure.MissingList.Count > 0)
            {
                Fail(dispatcher, string.Join(" ", closure.MissingList.Select(x => MissingText(library, x))));
                return;
            }

            if (action.NewPublisherName is { } publisherName)
            {
                await remote.SetPublisherName(publisherName);
                dispatcher.Dispatch(new PublisherNameLoadedAction(publisherName.Trim()));
            }

            LibraryLink? link = library.LinkOfRoot(action.Kind, action.ID);
            LibraryExport export = closure.Export;
            PublicationInfo info = await remote.Publish(new(link?.PublicationID, link?.Version ?? 0, action.Kind, action.ID, NameOf(library, action.Kind, action.ID), codec.Write(export)));
            PublishedPackage package = new(info.ID, info.LatestVersion, info.TimePublished, action.Kind, action.ID, export);

            dispatcher.Dispatch(new PublishedAction(info, package, codec.HashOf(export)));
        });
    }

    [EffectMethod]
    public Task HandleSubscribe(SubscribeAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            PublicationInfo info = await remote.ReadPublication(action.PublicationID);
            if (info.IsOwner || (Library.Contains(info.Kind, info.RootID) && !Library.IsReadOnly(info.Kind, info.RootID)))
            {
                Fail(dispatcher, PresentationTexts.ThisIsYourOwnPublication);
                return;
            }

            if (Library.LinkList.Any(x => x.PublicationID == info.ID))
            {
                Fail(dispatcher, PresentationTexts.YouHaveThisAlready);
                return;
            }

            if (await ReadPackage(dispatcher, info) is not { } package) return;

            SubscribeResult result = LibrarySubscription.Subscribe(Library, package, codec.HashOf(package.Export));
            if (result.KeptList.Count > 0)
            {
                toasts.ShowInfo(string.Format(PresentationTexts.KeptYourOwn, string.Join(", ", result.KeptList.Select(x => NameOf(Library, x.Kind, x.ID)))), true);
            }

            dispatcher.Dispatch(new SubscribedAction(package, codec.HashOf(package.Export)));
            toasts.ShowSuccess(string.Format(PresentationTexts.YouNowFollow, info.Name));
        });
    }

    [EffectMethod]
    public Task HandlePreview(UpdatePreviewAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            if (Library.LinkList.FirstOrDefault(x => x.ID == action.LinkID) is not { } link) return;

            PublicationInfo info = await remote.ReadPublication(link.PublicationID);
            if (await ReadPackage(dispatcher, info) is not { } package) return;

            string hash = codec.HashOf(package.Export);
            Library updated = LibrarySubscription.Update(Library, link.ID, package, hash);
            IReadOnlyList<LibraryDiffEntry> entryList = LibraryDiff.Between(
                Library.ClosureOf(link.RootKind, link.RootID).Export,
                updated.ClosureOf(link.RootKind, link.RootID).Export);

            dispatcher.Dispatch(new UpdatePreviewedAction(new(link.ID, package, hash, entryList)));
        });
    }

    // Takes the version that was shown, so what is accepted is what was read.
    [EffectMethod]
    public Task HandleAccept(UpdateAcceptAction action, IDispatcher dispatcher)
    {
        if (publicationState.Value.Preview is { } preview) dispatcher.Dispatch(new UpdateAcceptedAction(preview.LinkID, preview.Package, preview.Hash));

        return Task.CompletedTask;
    }

    [EffectMethod]
    public Task HandleUnpublish(UnpublishAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            try
            {
                await remote.Unpublish(action.PublicationID);
                dispatcher.Dispatch(new UnpublishedAction(action.PublicationID));
            }
            catch (RemoteException exception)
            {
                // Asked from a menu: there is no dialog to show why.
                toasts.ShowError(exception.Message, false);
                Fail(dispatcher, exception.Message);
            }
        });
    }

    // The latest version, checked. Null when the app cannot use it, which is then said.
    private async Task<PublishedPackage?> ReadPackage(IDispatcher dispatcher, PublicationInfo info)
    {
        PublicationVersion version = await remote.ReadVersion(info.ID, info.LatestVersion);
        if (!codec.IsValid(version.Json, info.Kind, info.RootID) || codec.Read(version.Json) is not { } export)
        {
            Fail(dispatcher, PresentationTexts.TheServerSentAPackageThe);
            return null;
        }

        return new(info.ID, version.Number, version.TimePublished, info.Kind, info.RootID, export);
    }

    private static string MissingText(Library library, LibraryClosureMissing missing)
    {
        string kind = missing.Kind.ToString().ToLowerInvariant();
        string neededBy = missing.NeededByID == missing.ID ? PresentationTexts.ThisItem : $"\"{NameOfAny(library, missing.NeededByID)}\"";

        return string.Format(PresentationTexts.UsesAThatIsNoLonger, neededBy, kind);
    }

    private static string NameOfAny(Library library, Guid id)
    {
        if (library.TryGetBlock(id, out FilterBlock? block)) return block.Name;
        if (library.TryGetGroup(id, out LibraryGroup? group)) return group.Name;

        return library.TryGetFilter(id, out Filter? filter) ? filter.Name : PresentationTexts.AnItem;
    }

    private static string NameOf(Library library, LibraryItemKindEnum kind, Guid id)
    {
        string name = LibrarySelectors.SelectItemName(kind, id)(new() { Library = library });

        return string.IsNullOrWhiteSpace(name) ? string.Format(PresentationTexts.Unnamed, kind.ToString().ToLowerInvariant()) : name;
    }

    private static void Fail(IDispatcher dispatcher, string message) => dispatcher.Dispatch(new PublicationFailedAction(message));

    private static async Task RunSafe(IDispatcher dispatcher, Func<Task> process)
    {
        try
        {
            await process();
        }
        catch (RemoteException exception)
        {
            Fail(dispatcher, exception.Message);
        }
    }
}
