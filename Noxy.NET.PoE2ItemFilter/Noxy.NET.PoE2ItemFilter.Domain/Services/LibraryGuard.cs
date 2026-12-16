using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

// The one place that keeps what is read-only as it is: whatever an edit is, the library it gives is checked here.
public static class LibraryGuard
{
    // False when an item that is read-only before the edit is gone or is another one after it.
    public static bool AllowsEdit(Library before, Library after)
    {
        return before.LinkList.SelectMany(x => x.ItemList).All(x => !before.IsReadOnly(x.Kind, x.ID) || ReferenceEquals(ItemOf(before, x), ItemOf(after, x)));
    }

    private static object? ItemOf(Library library, LibraryItemKey key)
    {
        return key.Kind switch
        {
            LibraryItemKindEnum.Color => library.TryGetColor(key.ID, out FilterColor? color) ? color : null,
            LibraryItemKindEnum.Block => library.TryGetBlock(key.ID, out FilterBlock? block) ? block : null,
            LibraryItemKindEnum.Group => library.TryGetGroup(key.ID, out LibraryGroup? group) ? group : null,
            LibraryItemKindEnum.Filter => library.TryGetFilter(key.ID, out Filter? filter) ? filter : null,
            LibraryItemKindEnum.Link => throw new InvalidOperationException("A link holds no links."),
            _ => throw new InvalidOperationException($"{key.Kind} is not a kind of library item.")
        };
    }
}
