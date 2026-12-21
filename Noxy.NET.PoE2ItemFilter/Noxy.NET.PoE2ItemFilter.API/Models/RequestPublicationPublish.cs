using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.API.Models;

// What a client sends, which may lack the name or the JSON: that is answered with a 400, not trusted. It is the Application's PublicationPublish once it has been checked.
public class RequestPublicationPublish
{
    public Guid? PublicationID { get; set; }
    public int BaseVersion { get; set; }
    public LibraryItemKindEnum Kind { get; set; }
    public Guid RootID { get; set; }
    public string? Name { get; set; }
    public string? Json { get; set; }
}
