using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

// A publication as one who may see it gets it. The publisher is named, never by email.
public record PublicationInfo(Guid ID, LibraryItemKindEnum Kind, Guid RootID, string Name, string PublisherName, int LatestVersion, DateTimeOffset TimePublished, bool IsOwner, bool IsWithdrawn);
