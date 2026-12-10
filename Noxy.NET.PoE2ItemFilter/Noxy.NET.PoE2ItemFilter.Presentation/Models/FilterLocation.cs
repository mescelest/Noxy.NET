namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The group and the block that the address of a page names: group/{id} and group/{id}/block/{id}. The sidebar opens the group and marks the block by it.
public sealed record FilterLocation(Guid? GroupID, Guid? BlockID)
{
    private const string GroupSegment = "group";
    private const string BlockSegment = "block";
    private const string SettingsSegment = "settings";

    public static string GroupPath(Guid groupID) => $"{GroupSegment}/{groupID}";

    public static string BlockPath(Guid groupID, Guid blockID) => $"{GroupPath(groupID)}/{BlockSegment}/{blockID}";

    // Where the sidebar's link of a group leads from here. What you are already on leads up one level: the open group to the overview, and from one of its blocks to the group.
    public string LinkToGroup(Guid groupID) => GroupID == groupID && BlockID is null ? string.Empty : GroupPath(groupID);

    public string LinkToBlock(Guid groupID, Guid blockID) => IsBlock(groupID, blockID) ? GroupPath(groupID) : BlockPath(groupID, blockID);

    public bool IsBlock(Guid groupID, Guid blockID) => GroupID == groupID && BlockID == blockID;

    // Where the link to the settings leads: to them, and from them to the overview, like the other links of the sidebar.
    public static string LinkToSettings(string relativePath) => PathOf(relativePath) == SettingsSegment ? string.Empty : SettingsSegment;

    private static string PathOf(string relativePath) => relativePath.Split('?', '#')[0].Trim('/');

    // The path is relative to the base of the app, as NavigationManager.ToBaseRelativePath gives it; a query or a fragment after it is not part of it.
    public static FilterLocation Of(string relativePath)
    {
        string[] segmentList = PathOf(relativePath).Split('/');

        if (segmentList.Length < 2 || segmentList[0] != GroupSegment || !Guid.TryParse(segmentList[1], out Guid groupID)) return new(null, null);

        bool hasBlock = segmentList.Length >= 4 && segmentList[2] == BlockSegment && Guid.TryParse(segmentList[3], out _);
        Guid? blockID = hasBlock ? Guid.Parse(segmentList[3]) : null;

        return new(groupID, blockID);
    }
}
