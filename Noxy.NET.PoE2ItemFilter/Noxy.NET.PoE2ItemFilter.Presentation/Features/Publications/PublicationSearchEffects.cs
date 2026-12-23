using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

// Asks the server what there is, reads what is opened, and brings it into the library.
public class PublicationSearchEffects(IPublicationRemote remote, IPackageCodec codec, IState<PublicationSearchState> state, IState<LibraryState> libraryState, IToastService toasts)
{
    [EffectMethod]
    public async Task HandleSearch(SearchAction action, IDispatcher dispatcher)
    {
        // The reducer has counted this question already.
        int number = state.Value.RequestNumber;
        try
        {
            dispatcher.Dispatch(new SearchedAction(number, await remote.Search(action.Search)));
        }
        catch (RemoteException exception)
        {
            dispatcher.Dispatch(new SearchFailedAction(number, exception.Message));
        }
    }

    [EffectMethod]
    public async Task HandleOpen(OpenPublicationAction action, IDispatcher dispatcher)
    {
        try
        {
            PublicationInfo info = await remote.ReadPublication(action.ID);
            PublicationVersion version = await remote.ReadVersion(info.ID, info.LatestVersion);
            if (!codec.IsValid(version.Json, info.Kind, info.RootID) || codec.Read(version.Json) is not { } export)
            {
                dispatcher.Dispatch(new OpenFailedAction(action.ID, PresentationTexts.TheServerSentAPackageThe));
                return;
            }

            PublishedPackage package = new(info.ID, version.Number, version.TimePublished, info.Kind, info.RootID, export);
            dispatcher.Dispatch(new PublicationOpenedAction(new(info, package, codec.HashOf(export))));
        }
        catch (RemoteException exception)
        {
            dispatcher.Dispatch(new OpenFailedAction(action.ID, exception.Message));
        }
    }

    [EffectMethod]
    public Task HandleCopy(CopyPublicationAction action, IDispatcher dispatcher)
    {
        if (OpenedOf(action.ID) is { } opened)
        {
            dispatcher.Dispatch(new CopiedAction(opened.Package));
            toasts.ShowSuccess(string.Format(PresentationTexts.ACopyOfWasAdded, opened.Info.Name));
        }

        return Task.CompletedTask;
    }

    // Restores at once when nothing here would change; otherwise shows what would.
    [EffectMethod]
    public Task HandleGetBack(GetBackAction action, IDispatcher dispatcher)
    {
        if (OpenedOf(action.ID) is not { } opened) return Task.CompletedTask;
        if (!opened.Info.IsOwner)
        {
            toasts.ShowError(PresentationTexts.ThisIsNotYourPublication);
            return Task.CompletedTask;
        }

        List<LibraryDiffEntry> changeList = ChangesOf(libraryState.Value.Library, opened.Package);

        if (changeList.Count == 0) Restore(opened.Info, opened.Package, opened.Hash, dispatcher);
        else dispatcher.Dispatch(new RestorePreviewedAction(new(opened.Package, opened.Hash, changeList)));

        return Task.CompletedTask;
    }

    [EffectMethod]
    public Task HandleAcceptRestore(AcceptRestoreAction action, IDispatcher dispatcher)
    {
        if (state.Value.Restore is { } preview && OpenedOf(preview.Package.PublicationID) is { } opened) Restore(opened.Info, preview.Package, preview.Hash, dispatcher);

        return Task.CompletedTask;
    }

    private OpenedPublication? OpenedOf(Guid id) => state.Value.Opened is { } opened && opened.Info.ID == id ? opened : null;

    private void Restore(PublicationInfo info, PublishedPackage package, string hash, IDispatcher dispatcher)
    {
        dispatcher.Dispatch(new RestoredAction(package, hash));
        // So that the item's row says how it stands.
        dispatcher.Dispatch(new PublicationCheckedAction([info.ID], [info]));
        toasts.ShowSuccess(string.Format(PresentationTexts.IsBackInYourLibrary, info.Name));
    }

    // What getting the package back would change. The package's items are compared as they are with the trash restored, so that edits
    // held there are shown; after them come the user's other items that get a trashed item back.
    private static List<LibraryDiffEntry> ChangesOf(Library library, PublishedPackage package)
    {
        Library restored = LibraryPublishing.WithTrashRestored(library, package);
        List<LibraryItemKey> hereList = [.. package.Keys.Where(x => restored.Contains(x.Kind, x.ID))];
        LibraryExport names = ExportOf(restored, _ => true);
        List<LibraryDiffEntry> changeList = [];

        if (hereList.Count > 0)
        {
            HashSet<LibraryItemKey> hereSet = [.. hereList];
            changeList.AddRange(LibraryDiff.Between(ExportOf(restored, hereSet.Contains), package.Export, names).Where(x => !library.IsReadOnly(x.Key.Kind, x.Key.ID)));
        }

        HashSet<LibraryItemKey> packageSet = [.. package.Keys];
        bool IsOther(LibraryItemKindEnum kind, Guid id) => !packageSet.Contains(new(kind, id));

        changeList.AddRange(LibraryDiff.Between(
            ExportOf(library, x => IsOther(x.Kind, x.ID) && x.Kind != LibraryItemKindEnum.Filter),
            ExportOf(restored, x => IsOther(x.Kind, x.ID) && x.Kind != LibraryItemKindEnum.Filter && library.Contains(x.Kind, x.ID)),
            names));

        // A package holds one filter, so the user's filters are compared one by one.
        foreach (Filter filter in library.FilterList.Where(x => IsOther(LibraryItemKindEnum.Filter, x.ID)))
        {
            if (restored.TryGetFilter(filter.ID, out Filter? after)) changeList.AddRange(LibraryDiff.Between(new() { Filter = filter }, new() { Filter = after }, names));
        }

        return changeList;
    }

    // The wanted items of the library, as a package would hold them.
    private static LibraryExport ExportOf(Library library, Func<LibraryItemKey, bool> isWanted)
    {
        return new()
        {
            ColorList = [.. library.ColorCollection.SelectMany(x => x.Value.Where(y => isWanted(new(LibraryItemKindEnum.Color, y.ID))).Select(y => new FilterColorExport(x.Key, y)))],
            BlockList = [.. library.BlockList.Where(x => isWanted(new(LibraryItemKindEnum.Block, x.ID)))],
            GroupList = [.. library.GroupList.Where(x => isWanted(new(LibraryItemKindEnum.Group, x.ID)))],
            Filter = library.FilterList.FirstOrDefault(x => isWanted(new(LibraryItemKindEnum.Filter, x.ID)))
        };
    }
}
