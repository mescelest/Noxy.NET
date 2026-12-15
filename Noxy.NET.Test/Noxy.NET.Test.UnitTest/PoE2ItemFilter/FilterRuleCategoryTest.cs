using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// A block's rules are of two kinds: what an item must be to match (conditions), and how a match is shown and sounded (styling). The editor has a tab for each.
public class FilterRuleCategoryTest
{
    public static TheoryData<FilterKeywordEnum> StylingKeywordList =>
    [
        FilterKeywordEnum.SetTextColor,
        FilterKeywordEnum.SetBorderColor,
        FilterKeywordEnum.SetBackgroundColor,
        FilterKeywordEnum.SetFontSize,
        FilterKeywordEnum.MinimapIcon,
        FilterKeywordEnum.PlayEffect,
        FilterKeywordEnum.PlayAlertSound,
        FilterKeywordEnum.PlayAlertSoundPositional,
        FilterKeywordEnum.CustomAlertSound,
        FilterKeywordEnum.CustomAlertSoundOptional,
        FilterKeywordEnum.DisableDropSound,
        FilterKeywordEnum.EnableDropSound
    ];

    public static TheoryData<FilterKeywordEnum> ConditionKeywordList =>
    [
        FilterKeywordEnum.Rarity,
        FilterKeywordEnum.ItemLevel,
        FilterKeywordEnum.StackSize,
        FilterKeywordEnum.Corrupted,
        FilterKeywordEnum.AlwaysShow
    ];

    [Theory]
    [MemberData(nameof(StylingKeywordList))]
    public void Keyword_OfStyling_IsStyling(FilterKeywordEnum keyword) => Assert.True(keyword.IsStyling);

    [Theory]
    [MemberData(nameof(ConditionKeywordList))]
    public void Keyword_OfCondition_IsNotStyling(FilterKeywordEnum keyword) => Assert.False(keyword.IsStyling);

    [Fact]
    public void Default_IsATextColorRuleThatPointsAtNoColorYet()
    {
        FilterRule rule = FilterRule.Default;

        FilterRule<FilterColorRef?> colorRule = Assert.IsType<FilterRule<FilterColorRef?>>(rule);
        Assert.Equal(FilterKeywordEnum.SetTextColor, rule.Keyword);
        Assert.Null(colorRule.Value);
    }

    [Fact]
    public void DefaultCondition_IsACondition_ThatTheEditorCanShowAsAControl()
    {
        FilterRule rule = FilterRule.DefaultCondition;

        Assert.False(rule.Keyword.IsStyling);
        Assert.NotEqual(typeof(FilterRule), rule.GetType());
    }

    [Fact]
    public void Block_CountsItsStylingRulesAndItsConditionsApart()
    {
        FilterBlock block = FilterBlock.Default with
        {
            RuleList = [FilterRule.FromKeyword(FilterKeywordEnum.SetTextColor), FilterRule.FromKeyword(FilterKeywordEnum.SetFontSize), FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel)]
        };

        Assert.Equal(2, block.StylingRuleCount);
        Assert.Equal(1, block.ConditionRuleCount);
        Assert.Equal(3, block.RuleCount);
    }

    [Fact]
    public void RuleOf_KeywordTheBlockSets_IsThatRule()
    {
        FilterRule fontSize = FilterRule.FromKeyword(FilterKeywordEnum.SetFontSize);
        FilterBlock block = FilterBlock.Default with { RuleList = [FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel), fontSize] };

        Assert.Same(fontSize, block.RuleOf(FilterKeywordEnum.SetFontSize));
    }

    [Fact]
    public void RuleOf_KeywordTheBlockDoesNotSet_IsNothing()
    {
        FilterBlock block = FilterBlock.Default with { RuleList = [FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel)] };

        Assert.Null(block.RuleOf(FilterKeywordEnum.SetTextColor));
    }
}
