using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// Which item of the library is meant.
public sealed record LibraryItemKey(LibraryItemKindEnum Kind, Guid ID);
