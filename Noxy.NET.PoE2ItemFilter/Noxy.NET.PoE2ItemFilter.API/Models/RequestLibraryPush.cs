using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.API.Models;

// What a client sends, which may lack anything: a missing list or a null item is answered with a 400, not trusted. The list is the Application's LibraryPush once it has been checked.
public class RequestLibraryPush
{
    public long BaseRevision { get; set; }
    public List<LibraryItem?>? ChangeList { get; set; }
}
