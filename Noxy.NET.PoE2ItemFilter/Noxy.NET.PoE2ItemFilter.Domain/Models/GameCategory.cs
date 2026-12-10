namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A group of terms as the picker shows it, in the order it shows them.
public sealed record GameCategory(string Name, IReadOnlyList<Guid> TermIDList);
