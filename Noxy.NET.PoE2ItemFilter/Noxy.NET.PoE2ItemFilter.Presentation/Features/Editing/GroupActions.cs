namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public record AddGroupAction;
public record RenameGroupAction(Guid GroupID, string Name);
public record MoveGroupAction(Guid GroupID, int Index);
public record RemoveGroupAction(Guid GroupID);
public record RemoveGroupsAction(IReadOnlyList<Guid> GroupIDList);
public record CloneGroupAction(Guid GroupID);
