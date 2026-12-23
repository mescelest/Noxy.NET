namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The group and the block that the address of a page names, and where the page was opened from. The editors are pages of the library: library/groups/{id} and library/blocks/{id}.
// A block opened from one of the groups of the filter has that group in the address (?group={id}); one opened from the library says so (?from=library). The sidebar opens the group and marks the block by it.
public sealed record FilterLocation(Guid? GroupID, Guid? BlockID, bool IsFromLibrary = false)
{
    private const string LibrarySegment = "library";
    private const string LibraryGroupSegment = "groups";
    private const string LibraryBlockSegment = "blocks";
    private const string SettingsSegment = "settings";
    private const string SearchSegment = "search";
    private const string ViewQuery = "view";
    private const string MineViewValue = "mine";

    // The addresses from before the editors moved into the library. They are read as before; the router sends them on to the new ones.
    private const string LegacyGroupSegment = "group";
    private const string LegacyBlockSegment = "block";

    private const string GroupQuery = "group";
    private const string FromQuery = "from";
    private const string ColorTypeQuery = "type";
    private const string FromLibraryValue = "library";

    // The page of the library, which opens on its first tab.
    public const string LibraryPath = LibrarySegment;

    // The search of publications, with everything one may see or only one's own.
    public const string SearchPath = SearchSegment;
    public const string SearchMinePath = $"{SearchSegment}?{ViewQuery}={MineViewValue}";

    public static bool IsMineView(string? view) => view == MineViewValue;

    public static string LinkToSearch(string relativePath) => PathOf(relativePath) == SearchSegment ? string.Empty : SearchSegment;

    public static string TabPath(LibraryTabEnum tab) => $"{LibrarySegment}/{LibraryTab.SegmentOf(tab)}";

    public static string ColorTabPath(ColorTabEnum tab)
    {
        string path = TabPath(LibraryTabEnum.Colors);

        return tab == ColorTabEnum.All ? path : $"{path}?{ColorTypeQuery}={ColorTab.SegmentOf(tab)}";
    }

    public static string GroupPath(Guid groupID, bool isFromLibrary = false) => $"{LibrarySegment}/{LibraryGroupSegment}/{groupID}{QueryOf(null, isFromLibrary)}";

    public static string BlockPath(Guid? groupID, Guid blockID, bool isFromLibrary = false) => $"{LibrarySegment}/{LibraryBlockSegment}/{blockID}{QueryOf(groupID, isFromLibrary)}";

    private static string QueryOf(Guid? groupID, bool isFromLibrary)
    {
        List<string> list = [];
        if (groupID is { } id) list.Add($"{GroupQuery}={id}");
        if (isFromLibrary) list.Add($"{FromQuery}={FromLibraryValue}");

        return list.Count == 0 ? string.Empty : $"?{string.Join('&', list)}";
    }

    // Where the sidebar's link of a group leads from here. What you are already on leads up one level: the open group to the overview, and from one of its blocks to the group.
    public string LinkToGroup(Guid groupID) => GroupID == groupID && BlockID is null ? string.Empty : GroupPath(groupID);

    public string LinkToBlock(Guid groupID, Guid blockID) => IsBlock(groupID, blockID) ? GroupPath(groupID) : BlockPath(groupID, blockID);

    public bool IsBlock(Guid groupID, Guid blockID) => GroupID == groupID && BlockID == blockID;

    // One level up from the page: a block to its group (or to the list of blocks when it has none), and a group to the overview (or to the list of groups when it was opened from the library).
    public string Up()
    {
        if (BlockID is not null) return GroupID is { } groupID ? GroupPath(groupID, IsFromLibrary) : TabPath(LibraryTabEnum.Blocks);
        if (GroupID is not null) return IsFromLibrary ? TabPath(LibraryTabEnum.Groups) : string.Empty;

        return string.Empty;
    }

    // Where the link to the settings leads: to them, and from them to the overview, like the other links of the sidebar.
    public static string LinkToSettings(string relativePath) => PathOf(relativePath) == SettingsSegment ? string.Empty : SettingsSegment;

    // Where the link to the library leads: to its page, and from the page itself to the overview. From an editor inside it, to the list of what it edits.
    public static string LinkToLibrary(string relativePath)
    {
        if (IsLibraryRoot(relativePath)) return string.Empty;

        string[] segmentList = SegmentListOf(relativePath);
        if (segmentList.Length != 3 || segmentList[0] != LibrarySegment) return LibraryPath;

        return segmentList[1] switch
        {
            LibraryGroupSegment => TabPath(LibraryTabEnum.Groups),
            LibraryBlockSegment => TabPath(LibraryTabEnum.Blocks),
            _ => LibraryPath
        };
    }

    // On the page of the library, or on an editor inside it.
    public static bool IsLibrary(string relativePath) => SegmentListOf(relativePath)[0] == LibrarySegment;

    // On the page of the library itself, with or without a tab named.
    public static bool IsLibraryRoot(string relativePath)
    {
        string[] segmentList = SegmentListOf(relativePath);

        return segmentList[0] == LibrarySegment && (segmentList.Length == 1 || segmentList.Length == 2 && LibraryTab.IsTab(segmentList[1]));
    }

    private static string PathOf(string relativePath) => relativePath.Split('?', '#')[0].Trim('/');

    private static string[] SegmentListOf(string relativePath) => PathOf(relativePath).Split('/');

    // What follows the question mark, without a fragment.
    private static string QueryStringOf(string relativePath)
    {
        string withoutFragment = relativePath.Split('#')[0];
        int start = withoutFragment.IndexOf('?');

        return start == -1 ? string.Empty : withoutFragment[(start + 1)..];
    }

    private static string? QueryValueOf(string query, string name)
    {
        foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] part = pair.Split('=', 2);
            if (part[0] == name) return part.Length == 2 ? part[1] : string.Empty;
        }

        return null;
    }

    // The path is relative to the base of the app, as NavigationManager.ToBaseRelativePath gives it; a fragment after it is not part of it.
    public static FilterLocation Of(string relativePath)
    {
        string[] segmentList = SegmentListOf(relativePath);
        string query = QueryStringOf(relativePath);

        if (segmentList[0] == LibrarySegment) return OfLibrary(segmentList, query);
        if (segmentList[0] == LegacyGroupSegment) return OfLegacy(segmentList);

        return new(null, null);
    }

    private static FilterLocation OfLibrary(string[] segmentList, string query)
    {
        if (segmentList.Length != 3 || !Guid.TryParse(segmentList[2], out Guid id)) return new(null, null);

        bool isFromLibrary = QueryValueOf(query, FromQuery) == FromLibraryValue;

        if (segmentList[1] == LibraryGroupSegment) return new(id, null, isFromLibrary);
        if (segmentList[1] != LibraryBlockSegment) return new(null, null);

        Guid? groupID = Guid.TryParse(QueryValueOf(query, GroupQuery), out Guid parsed) ? parsed : null;

        // A block with no group to come back to can only have been opened from the library.
        return new(groupID, id, isFromLibrary || groupID is null);
    }

    private static FilterLocation OfLegacy(string[] segmentList)
    {
        if (segmentList.Length < 2 || !Guid.TryParse(segmentList[1], out Guid groupID)) return new(null, null);

        bool hasBlock = segmentList.Length >= 4 && segmentList[2] == LegacyBlockSegment && Guid.TryParse(segmentList[3], out _);
        Guid? blockID = hasBlock ? Guid.Parse(segmentList[3]) : null;

        return new(groupID, blockID);
    }
}
