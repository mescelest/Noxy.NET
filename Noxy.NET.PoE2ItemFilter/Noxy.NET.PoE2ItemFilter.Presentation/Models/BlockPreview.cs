using System.Globalization;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// How a block shows as a chip. The colors and the font size are the block's own, so no stylesheet knows them; the width and the style of the border are the stylesheet's.
public sealed record BlockPreview(FilterBlock Block, IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> ColorCollection)
{
    // What the game draws when the block sets no font size.
    private const double GameFontSize = 32.0;

    public string Name => string.IsNullOrWhiteSpace(Block.Name) ? PresentationTexts.UnnamedBlock : Block.Name;

    public string Style
    {
        get
        {
            FilterColor textColor = ColorOf(FilterKeywordEnum.SetTextColor) ?? FilterColor.DefaultText;
            FilterColor backgroundColor = ColorOf(FilterKeywordEnum.SetBackgroundColor) ?? FilterColor.DefaultBackground;
            FilterColor borderColor = ColorOf(FilterKeywordEnum.SetBorderColor) ?? FilterColor.DefaultBorder;
            double fontSize = Block.RuleList.OfType<FilterRule<FilterFontSize>>().FirstOrDefault(rule => rule.Keyword == FilterKeywordEnum.SetFontSize)?.Value.Value ?? GameFontSize;

            return string.Create(CultureInfo.InvariantCulture, $"color: {textColor.ToHex()}; background-color: {backgroundColor.ToHex()}; border-color: {borderColor.ToHex()}; font-size: {fontSize / GameFontSize:0.00}rem;");
        }
    }

    // The color of the library that the block's rule points at. One that is gone is the default, as when the block sets none.
    private FilterColor? ColorOf(FilterKeywordEnum keyword)
    {
        Guid? id = Block.ColorIDOf(keyword);

        return id is null ? null : ColorCollection.Values.SelectMany(x => x).FirstOrDefault(x => x.ID == id);
    }
}
