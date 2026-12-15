using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

// One library item as the server keeps it. The JSON is null for a deleted one.
public record LibraryItem(LibraryItemKindEnum Kind, Guid ItemID, string? Json, bool IsDeleted);
