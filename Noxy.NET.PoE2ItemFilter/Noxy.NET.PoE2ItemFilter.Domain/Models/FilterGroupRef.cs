namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A filter's use of a library group. Only what belongs to the filter and not to the group: whether it is on, and (by its place in the list) its order.
public sealed record FilterGroupRef
{
    public Guid GroupID { get; init; }
    public bool IsEnabled { get; init; } = true;
}
