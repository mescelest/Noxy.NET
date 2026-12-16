using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// One item that differs between two packages, and for a changed one what differs.
public sealed record LibraryDiffEntry(LibraryItemKey Key, string Name, DiffChangeEnum Change, IReadOnlyList<LibraryDiffLine> LineList);

public sealed record LibraryDiffLine(DiffChangeEnum Change, string Text);
