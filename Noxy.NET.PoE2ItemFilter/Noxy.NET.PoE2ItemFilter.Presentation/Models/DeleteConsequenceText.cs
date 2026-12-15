using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What the delete dialog says about the item (or the several items) it is about: what it costs, so a delete is never a surprise. Delete is always allowed: this only tells.
public static class DeleteConsequenceText
{
    private const string Nothing = "Nothing uses it.";
    private const string NothingSeveral = "Nothing uses them.";

    // userCount is how many blocks, groups or filters use the items; itemCount is how many items are deleted.
    public static string Of(LibraryItemKindEnum kind, int userCount, int itemCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(userCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 1);

        bool isSeveral = itemCount > 1;
        string it = isSeveral ? "They" : "It";

        switch (kind)
        {
            case LibraryItemKindEnum.Color:
                return userCount == 0 ? NothingOf(isSeveral) : $"{CountText.Of(userCount, "block")} will lose {(isSeveral ? "these colors" : "this color")} and use the game's default.";
            case LibraryItemKindEnum.Block:
                return userCount == 0 ? NothingOf(isSeveral) : $"{it} will be removed from {CountText.Of(userCount, "group")}.";
            case LibraryItemKindEnum.Group:
                return userCount == 0 ? NothingOf(isSeveral) : $"{it} will be removed from {CountText.Of(userCount, "filter")}.";
            case LibraryItemKindEnum.Filter:
                return userCount == 0 ? NothingOf(isSeveral) : throw new ArgumentOutOfRangeException(nameof(userCount), userCount, "A filter is used by nothing.");
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of library item.");
        }
    }

    // "Delete Loud", "Delete 3 groups".
    public static string TitleOf(LibraryItemKindEnum kind, string name, int itemCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(itemCount, 1);

        string noun = NounOf(kind);

        if (itemCount > 1) return $"Delete {CountText.Of(itemCount, noun)}";

        return string.IsNullOrWhiteSpace(name) ? $"Delete unnamed {noun}" : $"Delete {name}";
    }

    private static string NothingOf(bool isSeveral) => isSeveral ? NothingSeveral : Nothing;

    private static string NounOf(LibraryItemKindEnum kind)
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
}
