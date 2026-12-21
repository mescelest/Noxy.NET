using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Resources;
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
                return placeCount == 0 ? PresentationTexts.ComesBackToNoBlock : string.Format(PresentationTexts.ThisColorBack, CountText.Of(placeCount, PresentationTexts.NounBlock), placeCount == 1 ? PresentationTexts.Gets : PresentationTexts.Get);
            case LibraryItemKindEnum.Block:
                return placeCount == 0 ? PresentationTexts.ComesBackInNoGroup : string.Format(PresentationTexts.ThisBlockAgain, CountText.Of(placeCount, PresentationTexts.NounGroup), placeCount == 1 ? PresentationTexts.Uses : PresentationTexts.Use);
            case LibraryItemKindEnum.Group:
                return placeCount == 0 ? PresentationTexts.ComesBackInNoFilter : string.Format(PresentationTexts.ThisGroupAgain, CountText.Of(placeCount, PresentationTexts.NounFilter), placeCount == 1 ? PresentationTexts.Uses : PresentationTexts.Use);
            case LibraryItemKindEnum.Filter:
                return placeCount == 0 ? "Comes back as it was" : throw new ArgumentOutOfRangeException(nameof(placeCount), placeCount, DomainTexts.AFilterWasUsedByNothing);
            case LibraryItemKindEnum.Link:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem);
        }
    }

    // What else comes back with the item, because it needs it and that is in the trash too. Null when nothing else does.
    public static string? AlsoOf(IReadOnlyList<TrashEntry> entryList)
    {
        if (entryList.Count == 0) return null;

        List<string> named = [.. entryList.Take(NamedLimit).Select(NamedText)];
        int rest = entryList.Count - named.Count;

        string list = rest > 0 ? string.Format(PresentationTexts.AndMore, string.Join(", ", named), rest) : JoinedText(named);

        return string.Format(PresentationTexts.AlsoBringsBack, list);
    }

    public static string NounOf(LibraryItemKindEnum kind)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => PresentationTexts.NounColor,
            LibraryItemKindEnum.Block => PresentationTexts.NounBlock,
            LibraryItemKindEnum.Group => PresentationTexts.NounGroup,
            LibraryItemKindEnum.Filter => PresentationTexts.NounFilter,
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem)
        };
    }

    private static string NamedText(TrashEntry entry) => $"{(string.IsNullOrWhiteSpace(entry.Name) ? PresentationTexts.UnnamedLowercase : entry.Name)} ({NounOf(entry.Kind)})";

    // "a", "a and b", "a, b and c".
    private static string JoinedText(List<string> named)
    {
        return named.Count switch
        {
            1 => named[0],
            _ => string.Format(PresentationTexts.And, string.Join(", ", named.Take(named.Count - 1)), named[^1])
        };
    }
}
