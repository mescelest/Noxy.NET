namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The names the breadcrumbs of an editor show: the open filter, and the group and the block of the page when it has them. Two of them are equal when the names are, so the breadcrumbs only redraw for a rename.
public sealed record EditorNames(string Filter, string? Group, string? Block);
