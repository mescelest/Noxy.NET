namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// The library after subscribing, and the items of the package that were not taken because the user has their own of the same ID.
public sealed record SubscribeResult(Library Library, IReadOnlyList<LibraryItemKey> KeptList);
