namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// The library after a fork, and the ID the forked item has now.
public sealed record ForkResult(Library Library, Guid RootID);
