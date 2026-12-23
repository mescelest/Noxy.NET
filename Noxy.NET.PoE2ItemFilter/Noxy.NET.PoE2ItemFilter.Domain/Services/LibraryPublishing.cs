using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

public static class LibraryPublishing
{
    // The user's own publication back in the library. What is in the trash comes back first, so that what used it uses it again; then every item takes the published content.
    public static Library WithRestored(Library library, PublishedPackage package, string hash)
    {
        if (!package.HasRoot) return library;

        Library result = WithTrashRestored(library, package);
        foreach (LibraryItemKey key in package.Keys)
        {
            // A subscribed item stays as its subscription has it.
            if (result.Contains(key.Kind, key.ID) && result.IsReadOnly(key.Kind, key.ID)) continue;

            result = LibrarySubscription.With(result, package.Export, key);
        }

        return WithPublished(result, package, hash);
    }

    // The library with what the trash holds of the package back in its places.
    public static Library WithTrashRestored(Library library, PublishedPackage package)
    {
        Library result = library;
        foreach (LibraryItemKey key in package.Keys)
        {
            foreach (TrashEntry entry in result.TrashList.Where(x => x.Kind == key.Kind && x.ItemID == key.ID).ToList()) result = result.Restore(entry.ID);
        }

        return result;
    }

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
