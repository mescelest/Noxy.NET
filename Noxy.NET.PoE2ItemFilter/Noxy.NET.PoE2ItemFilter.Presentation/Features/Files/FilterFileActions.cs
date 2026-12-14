namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Files;

public record ExportFilterAction;
public record ImportFilterAction;
public record ExportGroupAction(Guid GroupID);
public record ExportGroupsAction(IReadOnlyList<Guid> GroupIDList);
public record ImportGroupsAction;
public record ExportBlockAction(Guid GroupID, Guid BlockID);
public record ImportBlockAction(Guid GroupID);

// Compile the filter and write it where the game reads it.
public record SaveFilterAction;

// Every operation above ends with this one, whether it worked, was cancelled or failed.
public record FilterFileFinishedAction;
