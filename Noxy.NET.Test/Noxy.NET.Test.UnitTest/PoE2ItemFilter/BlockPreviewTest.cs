using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// How a block shows as a chip: its name, and the colors and font size it sets, which no stylesheet can know.
public class BlockPreviewTest
{
    private static FilterColor ColorOf(int red, int green, int blue, int alpha) => new() { Name = "Test", Red = red, Green = green, Blue = blue, Alpha = alpha };

    private static FilterBlock BlockOf(params FilterRule[] ruleList) => FilterBlock.Default with { RuleList = [.. ruleList] };

    private static FilterRule ColorRule(FilterKeywordEnum keyword, FilterColor color) => new FilterRule<FilterColor?> { Keyword = keyword, Value = color };

    [Fact]
    public void Name_OfNamedBlock_IsItsName()
    {
        BlockPreview preview = new(BlockOf() with { Name = "Currency" });

        Assert.Equal("Currency", preview.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Name_OfBlockWithoutName_SaysUnnamed(string name)
    {
        BlockPreview preview = new(BlockOf() with { Name = name });

        Assert.Equal("Unnamed block", preview.Name);
    }

    [Fact]
    public void Style_OfBlockWithNoRules_UsesTheDefaultColors()
    {
        BlockPreview preview = new(BlockOf());

        Assert.Contains($"color: {FilterColor.DefaultText.ToHex()}", preview.Style);
        Assert.Contains($"background-color: {FilterColor.DefaultBackground.ToHex()}", preview.Style);
        Assert.Contains($"border-color: {FilterColor.DefaultBorder.ToHex()}", preview.Style);
    }

    [Fact]
    public void Style_OfBlockThatSetsColors_UsesThem()
    {
        BlockPreview preview = new(BlockOf(
            ColorRule(FilterKeywordEnum.SetTextColor, ColorOf(1, 2, 3, 255)),
            ColorRule(FilterKeywordEnum.SetBackgroundColor, ColorOf(4, 5, 6, 255)),
            ColorRule(FilterKeywordEnum.SetBorderColor, ColorOf(7, 8, 9, 255))));

        Assert.Contains("color: #010203FF", preview.Style);
        Assert.Contains("background-color: #040506FF", preview.Style);
        Assert.Contains("border-color: #070809FF", preview.Style);
    }

    [Fact]
    public void Style_OfBlockWithNoFontSize_IsTheGameDefaultSize()
    {
        BlockPreview preview = new(BlockOf());

        Assert.Contains("font-size: 1.00rem", preview.Style);
    }

    [Fact]
    public void Style_OfBlockThatSetsFontSize_ScalesItAgainstTheGameDefault()
    {
        BlockPreview preview = new(BlockOf(new FilterRule<FilterFontSize> { Keyword = FilterKeywordEnum.SetFontSize, Value = new FilterFontSize(16) }));

        Assert.Contains("font-size: 0.50rem", preview.Style);
    }

    [Fact]
    public void Style_LeavesTheBorderWidthToTheStylesheet()
    {
        BlockPreview preview = new(BlockOf());

        Assert.DoesNotContain("px", preview.Style);
    }
}
