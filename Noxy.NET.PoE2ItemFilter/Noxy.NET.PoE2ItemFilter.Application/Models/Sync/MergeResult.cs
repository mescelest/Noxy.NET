namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

// ItemList is the merged library only when nothing is left to ask.
public sealed record MergeResult(IReadOnlyList<LibraryItem> ItemList, IReadOnlyList<MergeConflict> ConflictList);
