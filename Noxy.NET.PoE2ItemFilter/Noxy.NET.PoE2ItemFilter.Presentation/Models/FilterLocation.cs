namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The group and the block that the address of a page names: group/{id} and group/{id}/block/{id}. The sidebar opens the group and marks the block by it.
public sealed record FilterLocation(Guid? GroupID, Guid? BlockID)
{
    private const string GroupSegment = "group";
    private const string BlockSegment = "block";

    public static string GroupPath(Guid groupID) => $"{GroupSegment}/{groupID}";

    public static string BlockPath(Guid groupID, Guid blockID) => $"{GroupPath(groupID)}/{BlockSegment}/{blockID}";

    // The path is relative to the base of the app, as NavigationManager.ToBaseRelativePath gives it; a query or a fragment after it is not part of it.
    public static FilterLocation Of(string relativePath)
    {
        string path = relativePath.Split('?', '#')[0].Trim('/');
        string[] segmentList = path.Split('/');

        if (segmentList.Length < 2 || segmentList[0] != GroupSegment || !Guid.TryParse(segmentList[1], out Guid groupID)) return new(null, null);

        bool hasBlock = segmentList.Length >= 4 && segmentList[2] == BlockSegment && Guid.TryParse(segmentList[3], out _);
        Guid? blockID = hasBlock ? Guid.Parse(segmentList[3]) : null;

        return new(groupID, blockID);
    }
}
