namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A rule's color: the library color it points at, so a color is edited in one place.
public sealed record FilterColorRef(Guid ColorID);
