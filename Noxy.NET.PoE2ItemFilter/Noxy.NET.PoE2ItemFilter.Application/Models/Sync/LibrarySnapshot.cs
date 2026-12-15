namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

public record LibrarySnapshot(long Revision, IReadOnlyList<LibraryItem> ItemList);
