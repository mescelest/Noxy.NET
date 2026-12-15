using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What a library item says of where it is used: "Not used", "Used in 1 group", "Used in 3 groups". The kind is the one of the item, and the text names what uses it.
public static class UsageText
{
    private const string NotUsed = "Not used";

    public static string Of(LibraryItemKindEnum kind, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        string user = UserOf(kind);

        return count == 0 ? NotUsed : $"Used in {CountText.Of(count, user)}";
    }

    // What uses an item of the kind.
    private static string UserOf(LibraryItemKindEnum kind)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => "block",
            LibraryItemKindEnum.Block => "group",
            LibraryItemKindEnum.Group => "filter",
            LibraryItemKindEnum.Filter => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A filter is used by nothing: it has no usage text."),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of library item.")
        };
    }
}
