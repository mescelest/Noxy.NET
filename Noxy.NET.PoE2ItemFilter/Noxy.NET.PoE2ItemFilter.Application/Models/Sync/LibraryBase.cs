namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

// The server's items as the device last saw them, and whose they were. What differs from them is what was changed since.
public record LibraryBase(string Address, string? Email, long Revision, IReadOnlyList<LibraryItem> ItemList);
