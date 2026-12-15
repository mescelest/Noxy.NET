namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// The online version of an owned library item, and the version last published. Nothing reads it yet.
public sealed record ItemPublishLink
{
    public Guid OnlineID { get; init; }
    public int Version { get; init; }
}
