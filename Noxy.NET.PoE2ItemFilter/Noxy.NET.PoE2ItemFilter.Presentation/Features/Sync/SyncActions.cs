using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;

public record SyncConflictsFoundAction(IReadOnlyList<MergeConflict> ConflictList);
public record SyncChooseAction(MergeStamp Stamp, MergeChoiceEnum Choice);
public record SyncApplyAction;

// Asked every minute: sends what the server has not taken.
public record SyncRetryAction;
