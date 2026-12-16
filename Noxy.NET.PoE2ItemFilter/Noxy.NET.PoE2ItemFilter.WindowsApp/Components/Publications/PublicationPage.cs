using Microsoft.AspNetCore.Components;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.PoE2ItemFilter.WindowsApp.Components.Publications;

// Where to go after a fork or a remove, when the page shown is of the item it was asked about.
public static class PublicationPage
{
    // To the copy, when a fork made one of the item itself. Up, when the item is gone and there is no copy of it to show.
    public static void Follow(NavigationManager navigation, Library library, LibraryItemKindEnum kind, Guid id, Guid? copyID)
    {
        FilterLocation location = FilterLocation.Of(navigation.ToBaseRelativePath(navigation.Uri));
        bool isShown = location.BlockID == id || (location.BlockID is null && location.GroupID == id);
        if (!isShown) return;

        if (copyID is { } copy && kind == LibraryItemKindEnum.Group) navigation.NavigateTo(FilterLocation.GroupPath(copy));
        else if (copyID is { } block && kind == LibraryItemKindEnum.Block) navigation.NavigateTo(FilterLocation.BlockPath(null, block, location.IsFromLibrary));
        else if (!library.Contains(kind, id)) navigation.NavigateTo(location.Up());
    }
}
