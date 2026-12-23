namespace Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

// One page of a search, the newest first, and whether there is another after it.
public record PublicationSearchResult(IReadOnlyList<PublicationInfo> List, bool HasMore);
