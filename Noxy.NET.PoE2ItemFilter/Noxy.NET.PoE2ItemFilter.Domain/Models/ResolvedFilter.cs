namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A filter with its groups, and their blocks, looked up in the library. Equal when it holds the same instances.
public sealed record ResolvedFilter(Filter Filter, IReadOnlyList<ResolvedGroup> GroupList)
{
    public Guid ID => Filter.ID;
    public string Name => Filter.Name;

    // An item that several blocks use counts once.
    public int OutdatedCount => GroupList.SelectMany(g => g.BlockList).SelectMany(b => b.BaseTypeList).Distinct().Count(x => x.IsOutdated);

    // The first block, in the order they are shown, that uses a base type the game no longer has.
    public (Guid GroupID, Guid BlockID)? FirstOutdated()
    {
        foreach (ResolvedGroup group in GroupList)
        {
            FilterBlock? block = group.BlockList.FirstOrDefault(b => b.OutdatedCount > 0);
            if (block is not null) return (group.ID, block.ID);
        }

        return null;
    }

    public bool Equals(ResolvedFilter? other)
    {
        return other is not null && ReferenceEquals(Filter, other.Filter) && GroupList.Count == other.GroupList.Count && GroupList.Zip(other.GroupList).All(x => x.First.Equals(x.Second));
    }

    public override int GetHashCode() => Filter.GetHashCode();
}
