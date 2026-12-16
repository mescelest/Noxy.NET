using System.ComponentModel;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What the address and the page say of each tab of the library: library/{segment}.
public static class LibraryTab
{
    public static IReadOnlyList<LibraryTabEnum> All { get; } = [LibraryTabEnum.Colors, LibraryTabEnum.Blocks, LibraryTabEnum.Groups, LibraryTabEnum.Filters, LibraryTabEnum.Trash];

    public static string SegmentOf(LibraryTabEnum tab)
    {
        return tab switch
        {
            LibraryTabEnum.Colors => "colors",
            LibraryTabEnum.Blocks => "blocks",
            LibraryTabEnum.Groups => "groups",
            LibraryTabEnum.Filters => "filters",
            LibraryTabEnum.Trash => "trash",
            _ => throw new InvalidEnumArgumentException(nameof(tab), (int)tab, typeof(LibraryTabEnum))
        };
    }

    public static string TitleOf(LibraryTabEnum tab)
    {
        return tab switch
        {
            LibraryTabEnum.Colors => PresentationTexts.Colors,
            LibraryTabEnum.Blocks => PresentationTexts.Blocks,
            LibraryTabEnum.Groups => PresentationTexts.Groups,
            LibraryTabEnum.Filters => PresentationTexts.Filters,
            LibraryTabEnum.Trash => PresentationTexts.Trash,
            _ => throw new InvalidEnumArgumentException(nameof(tab), (int)tab, typeof(LibraryTabEnum))
        };
    }

    public static bool IsTab(string? segment) => All.Any(x => string.Equals(SegmentOf(x), segment, StringComparison.OrdinalIgnoreCase));

    // The tab of the segment. The library page without one, or with one that is no tab, shows the first.
    public static LibraryTabEnum Of(string? segment) => All.FirstOrDefault(x => string.Equals(SegmentOf(x), segment, StringComparison.OrdinalIgnoreCase));
}
