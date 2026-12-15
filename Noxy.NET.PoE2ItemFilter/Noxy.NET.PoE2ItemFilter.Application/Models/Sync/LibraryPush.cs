namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

public record LibraryPush(long BaseRevision, IReadOnlyList<LibraryItem> ChangeList);
