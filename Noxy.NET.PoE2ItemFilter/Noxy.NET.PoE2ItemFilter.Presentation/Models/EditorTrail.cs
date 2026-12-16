namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// One step of the breadcrumbs over an editor. The step that is the page itself has no address.
public sealed record Crumb(string Text, string? Href);

// The breadcrumbs over the editor of a group or a block: where you came from (the filter, or the library), then what you opened.
public static class EditorTrail
{
    private static string LibraryText => PresentationTexts.Library;
    private static string GroupsText => PresentationTexts.Groups;
    private static string BlocksText => PresentationTexts.Blocks;
    private static string UnnamedFilter => PresentationTexts.UnnamedFilter;
    private static string UnnamedGroup => PresentationTexts.UnnamedGroup;
    private static string UnnamedBlock => PresentationTexts.UnnamedBlock;

    public static IReadOnlyList<Crumb> Of(FilterLocation location, string filterName, string? groupName, string? blockName)
    {
        if (location.BlockID is not null) return OfBlock(location, filterName, groupName, blockName);
        if (location.GroupID is not null) return [.. RootOf(location, filterName), new(NameOf(groupName, UnnamedGroup), null)];

        return [];
    }

    private static List<Crumb> OfBlock(FilterLocation location, string filterName, string? groupName, string? blockName)
    {
        Crumb block = new(NameOf(blockName, UnnamedBlock), null);

        if (location.GroupID is not { } groupID) return [new(LibraryText, FilterLocation.LibraryPath), new(BlocksText, FilterLocation.TabPath(LibraryTabEnum.Blocks)), block];

        return [.. RootOf(location, filterName), new(NameOf(groupName, UnnamedGroup), FilterLocation.GroupPath(groupID, location.IsFromLibrary)), block];
    }

    // Where the editor was opened from: the filter, or the library with its list of groups.
    private static List<Crumb> RootOf(FilterLocation location, string filterName)
    {
        if (location.IsFromLibrary) return [new(LibraryText, FilterLocation.LibraryPath), new(GroupsText, FilterLocation.TabPath(LibraryTabEnum.Groups))];

        return [new(NameOf(filterName, UnnamedFilter), string.Empty)];
    }

    private static string NameOf(string? name, string unnamed) => string.IsNullOrWhiteSpace(name) ? unnamed : name;
}
