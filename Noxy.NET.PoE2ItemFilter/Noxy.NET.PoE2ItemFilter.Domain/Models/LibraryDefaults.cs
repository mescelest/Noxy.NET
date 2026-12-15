namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// What the library does by default, in one place, so a later decision is one change.
public static class LibraryDefaults
{
    // How many days the trash keeps a deleted item. Null: until the user empties the trash. Nothing reads it yet: how long is not decided (the spec leaves it open), and an item is never dropped for age.
    public static readonly int? TrashDays = null;
}
