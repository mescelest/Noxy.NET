namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A group with its blocks looked up in the library, for what the screens show of it. Two of them are equal when they hold the same instances, so a selection of one only changes when what it shows changed.
public sealed record ResolvedGroup(LibraryGroup Group, IReadOnlyList<FilterBlock> BlockList)
{
    public Guid ID => Group.ID;
    public string Name => Group.Name;
    public int BlockCount => BlockList.Count;
    public int RuleCount => BlockList.Sum(b => b.RuleCount);
    public int ShowCount => BlockList.Count(b => b.IsShow);
    public int HideCount => BlockList.Count(b => !b.IsShow);

    // An item that several blocks use counts once.
    public int OutdatedCount => BlockList.SelectMany(b => b.BaseTypeList).Distinct().Count(x => x.IsOutdated);

    public string ToGroupID() => Group.ToGroupID();

    public bool Equals(ResolvedGroup? other)
    {
        return other is not null && ReferenceEquals(Group, other.Group) && BlockList.Count == other.BlockList.Count && BlockList.Zip(other.BlockList).All(x => ReferenceEquals(x.First, x.Second));
    }

    public override int GetHashCode() => Group.GetHashCode();
}
