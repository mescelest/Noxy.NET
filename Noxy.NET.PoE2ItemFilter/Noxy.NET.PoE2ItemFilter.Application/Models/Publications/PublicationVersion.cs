namespace Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

// The JSON is a package: a LibraryExport.
public record PublicationVersion(Guid PublicationID, int Number, DateTimeOffset TimePublished, string Json);
