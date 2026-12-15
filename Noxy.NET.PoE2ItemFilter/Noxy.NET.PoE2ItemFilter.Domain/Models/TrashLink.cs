namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// One place that used a deleted item, so that restoring the item puts it back there. Owner is the block, group or filter that held it, Index its place in it.
// A deleted color was a rule of a block (Rule); a deleted group was a use in a filter (GroupRef). A deleted block was an ID in a group: neither is set.
public sealed record TrashLink
{
    public Guid OwnerID { get; init; }
    public int Index { get; init; }
    public FilterRule? Rule { get; init; }
    public FilterGroupRef? GroupRef { get; init; }
}
