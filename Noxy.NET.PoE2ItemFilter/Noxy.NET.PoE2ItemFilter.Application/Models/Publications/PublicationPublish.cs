using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

// With no publication ID it makes a new publication; else it is the next version after the base.
public record PublicationPublish(Guid? PublicationID, int BaseVersion, LibraryItemKindEnum Kind, Guid RootID, string Name, string Json);
