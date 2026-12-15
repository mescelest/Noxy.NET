namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// Where a subscribed library item comes from online. Nothing reads it yet: the server pieces come later.
public sealed record ItemOrigin
{
    public Guid OnlineID { get; init; }
    public int Version { get; init; }
}
