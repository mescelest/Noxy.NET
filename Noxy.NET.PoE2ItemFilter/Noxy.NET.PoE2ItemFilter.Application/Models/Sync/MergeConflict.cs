using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

// An item changed here and elsewhere in ways that do not go together. The lists say what each side did; UsedByList names what started using an item the other side deleted.
public sealed record MergeConflict(
    MergeStamp Stamp,
    MergeConflictEnum Reason,
    string Name,
    bool CanKeepBoth,
    IReadOnlyList<LibraryDiffEntry> MineList,
    IReadOnlyList<LibraryDiffEntry> TheirsList,
    IReadOnlyList<string> UsedByList);
