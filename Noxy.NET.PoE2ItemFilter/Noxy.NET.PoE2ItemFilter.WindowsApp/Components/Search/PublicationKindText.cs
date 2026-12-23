using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.WindowsApp.Components.Search;

// What a kind of publication is called.
public static class PublicationKindText
{
    public static string Title(LibraryItemKindEnum kind)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => AppTexts.Color,
            LibraryItemKindEnum.Block => AppTexts.Block,
            LibraryItemKindEnum.Group => AppTexts.Group,
            LibraryItemKindEnum.Filter => AppTexts.Filter,
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A link is not published."),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of library item.")
        };
    }
}
