using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

public static class LibraryPublishing
{
    // The library remembering what was just published. What is read-only stays with its subscription: publishing a filter that uses it does not make it the user's.
    public static Library WithPublished(Library library, PublishedPackage package, string hash)
    {
        LibraryLink? link = library.LinkList.FirstOrDefault(x => x.PublicationID == package.PublicationID && x.Role == PublicationRoleEnum.Owner);
        LibraryLink published = (link ?? new LibraryLink { PublicationID = package.PublicationID, Role = PublicationRoleEnum.Owner }) with
        {
            Version = package.Version,
            VersionTime = package.TimePublished,
            RootKind = package.RootKind,
            RootID = package.RootID,
            ItemList = [.. package.Keys.Where(x => !library.IsReadOnly(x.Kind, x.ID))],
            Hash = hash
        };

        return library.WithLink(published);
    }
}
