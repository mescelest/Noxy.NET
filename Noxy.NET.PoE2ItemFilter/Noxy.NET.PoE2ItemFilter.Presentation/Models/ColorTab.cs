using System.ComponentModel;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The sub-tabs over the colors of the library: all of them, or the ones of one type. The address names the chosen one (?type=text).
public static class ColorTab
{
    public static IReadOnlyList<ColorTabEnum> All { get; } = Enum.GetValues<ColorTabEnum>();

    public static string SegmentOf(ColorTabEnum tab) => tab switch
    {
        ColorTabEnum.All => "all",
        ColorTabEnum.Text => "text",
        ColorTabEnum.Border => "border",
        ColorTabEnum.Background => "background",
        _ => throw new InvalidEnumArgumentException(nameof(tab), (int)tab, typeof(ColorTabEnum))
    };

    // Whatever the case. None, or one that is no sub-tab, is all of them.
    public static ColorTabEnum Of(string? segment) => All.FirstOrDefault(x => string.Equals(SegmentOf(x), segment, StringComparison.OrdinalIgnoreCase));

    public static string TitleOf(ColorTabEnum tab) => TypeOf(tab)?.ToText() ?? PresentationTexts.ColorTabAll;

    public static FilterColorTypeEnum? TypeOf(ColorTabEnum tab) => tab switch
    {
        ColorTabEnum.All => null,
        ColorTabEnum.Text => FilterColorTypeEnum.Text,
        ColorTabEnum.Border => FilterColorTypeEnum.Border,
        ColorTabEnum.Background => FilterColorTypeEnum.Background,
        _ => throw new InvalidEnumArgumentException(nameof(tab), (int)tab, typeof(ColorTabEnum))
    };
}
