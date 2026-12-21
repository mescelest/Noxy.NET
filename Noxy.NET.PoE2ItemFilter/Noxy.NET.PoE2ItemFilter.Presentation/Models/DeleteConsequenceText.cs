using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Resources;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What the delete dialog says about the item (or the several items) it is about: what it costs, so a delete is never a surprise. Delete is always allowed: this only tells.
public static class DeleteConsequenceText
{
    private static string Nothing => PresentationTexts.NothingUsesIt;
    private static string NothingSeveral => PresentationTexts.NothingUsesThem;

    // userCount is how many blocks, groups or filters use the items; itemCount is how many items are deleted.
    public static string Of(LibraryItemKindEnum kind, int userCount, int itemCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(userCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 1);

        bool isSeveral = itemCount > 1;
        string it = isSeveral ? PresentationTexts.They : PresentationTexts.It;

        switch (kind)
        {
            case LibraryItemKindEnum.Color:
                return userCount == 0 ? NothingOf(isSeveral) : string.Format(PresentationTexts.WillLoseAndUseTheGames, CountText.Of(userCount, PresentationTexts.NounBlock), isSeveral ? PresentationTexts.TheseColors : PresentationTexts.ThisColor);
            case LibraryItemKindEnum.Block:
                return userCount == 0 ? NothingOf(isSeveral) : string.Format(PresentationTexts.WillBeRemovedFrom, it, CountText.Of(userCount, PresentationTexts.NounGroup));
            case LibraryItemKindEnum.Group:
                return userCount == 0 ? NothingOf(isSeveral) : string.Format(PresentationTexts.WillBeRemovedFrom, it, CountText.Of(userCount, PresentationTexts.NounFilter));
            case LibraryItemKindEnum.Filter:
                return userCount == 0 ? NothingOf(isSeveral) : throw new ArgumentOutOfRangeException(nameof(userCount), userCount, DomainTexts.AFilterIsUsedByNothing);
            case LibraryItemKindEnum.Link:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem);
        }
    }

    // "Delete Loud", "Delete 3 groups".
    public static string TitleOf(LibraryItemKindEnum kind, string name, int itemCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 1);

        string noun = NounOf(kind);

        if (itemCount > 1) return string.Format(PresentationTexts.Delete, CountText.Of(itemCount, noun));

        return string.IsNullOrWhiteSpace(name) ? string.Format(PresentationTexts.DeleteUnnamed, noun) : string.Format(PresentationTexts.Delete, name);
    }

    private static string NothingOf(bool isSeveral) => isSeveral ? NothingSeveral : Nothing;

    private static string NounOf(LibraryItemKindEnum kind)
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
}
