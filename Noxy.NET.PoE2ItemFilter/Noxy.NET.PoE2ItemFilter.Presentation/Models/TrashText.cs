using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What a row of the trash says before the user restores it.
public static class TrashText
{
    // How many entries are named in "Also brings back": the rest are counted.
    private const int NamedLimit = 3;

    // What the restore puts back, besides the item: the places that used it, which still exist. The count is those places.
    public static string EffectOf(LibraryItemKindEnum kind, int placeCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(placeCount);

        switch (kind)
        {
            case LibraryItemKindEnum.Color:
                return placeCount == 0 ? "Comes back to no block" : $"{CountText.Of(placeCount, "block")} {(placeCount == 1 ? "gets" : "get")} this color back";
            case LibraryItemKindEnum.Block:
                return placeCount == 0 ? "Comes back in no group" : $"{CountText.Of(placeCount, "group")} {(placeCount == 1 ? "uses" : "use")} this block again";
            case LibraryItemKindEnum.Group:
                return placeCount == 0 ? "Comes back in no filter" : $"{CountText.Of(placeCount, "filter")} {(placeCount == 1 ? "uses" : "use")} this group again";
            case LibraryItemKindEnum.Filter:
                return placeCount == 0 ? "Comes back as it was" : throw new ArgumentOutOfRangeException(nameof(placeCount), placeCount, "A filter was used by nothing.");
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of library item.");
        }
    }

    // What else comes back with the item, because it needs it and that is in the trash too. Null when nothing else does.
    public static string? AlsoOf(IReadOnlyList<TrashEntry> entryList)
    {
        if (entryList.Count == 0) return null;

        List<string> named = [.. entryList.Take(NamedLimit).Select(NamedText)];
        int rest = entryList.Count - named.Count;

        string list = rest > 0 ? $"{string.Join(", ", named)} and {rest} more" : JoinedText(named);

        return $"Also brings back {list}.";
    }

    public static string NounOf(LibraryItemKindEnum kind)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => "color",
            LibraryItemKindEnum.Block => "block",
            LibraryItemKindEnum.Group => "group",
            LibraryItemKindEnum.Filter => "filter",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of library item.")
        };
    }

    private static string NamedText(TrashEntry entry) => $"{(string.IsNullOrWhiteSpace(entry.Name) ? "unnamed" : entry.Name)} ({NounOf(entry.Kind)})";

    // "a", "a and b", "a, b and c".
    private static string JoinedText(List<string> named)
    {
        return named.Count switch
        {
            1 => named[0],
            _ => $"{string.Join(", ", named.Take(named.Count - 1))} and {named[^1]}"
        };
    }
}
