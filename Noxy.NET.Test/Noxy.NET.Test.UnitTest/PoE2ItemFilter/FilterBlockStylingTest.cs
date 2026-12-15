using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The styling a block sets: a color of a type is there or not (the default is not to set it), and the drop sound is one of three, never two rules that disagree.
public class FilterBlockStylingTest
{
    private static FilterBlock BlockOf(params FilterRule[] ruleList) => FilterBlock.Default with { RuleList = ruleList };

    private static FilterColor ColorOf(int red) => new() { Name = "Test", Red = red, Green = 0, Blue = 0, Alpha = 255 };

    #region -- Colors --

    [Fact]
    public void WithColor_OnBlockWithoutTheRule_AddsIt()
    {
        FilterColor color = ColorOf(10);

        FilterBlock result = BlockOf().WithColor(FilterKeywordEnum.SetTextColor, color);

        FilterRule<FilterColorRef?> rule = Assert.IsType<FilterRule<FilterColorRef?>>(result.RuleOf(FilterKeywordEnum.SetTextColor));
        Assert.Equal(new FilterColorRef(color.ID), rule.Value);
    }

    [Fact]
    public void WithColor_OnBlockWithTheRule_ChangesItAndKeepsItsPlaceAndID()
    {
        FilterRule before = FilterRule.FromKeyword(FilterKeywordEnum.SetTextColor);
        FilterRule other = FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel);
        FilterColor color = ColorOf(20);

        FilterBlock result = BlockOf(before, other).WithColor(FilterKeywordEnum.SetTextColor, color);

        Assert.Equal(2, result.RuleList.Count);
        Assert.Equal(before.ID, result.RuleList[0].ID);
        Assert.Equal(new FilterColorRef(color.ID), ((FilterRule<FilterColorRef?>)result.RuleList[0]).Value);
        Assert.Same(other, result.RuleList[1]);
    }

    [Fact]
    public void WithColor_ToNoColor_RemovesTheRule()
    {
        FilterBlock result = BlockOf(FilterRule.FromKeyword(FilterKeywordEnum.SetTextColor), FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel)).WithColor(FilterKeywordEnum.SetTextColor, null);

        Assert.Null(result.RuleOf(FilterKeywordEnum.SetTextColor));
        Assert.Single(result.RuleList);
    }

    [Fact]
    public void WithColor_ToNoColor_OnBlockWithoutTheRule_ChangesNothing()
    {
        FilterBlock result = BlockOf().WithColor(FilterKeywordEnum.SetBorderColor, null);

        Assert.Empty(result.RuleList);
    }

    #endregion -- Colors --

    #region -- Drop sound --

    [Fact]
    public void DropSound_OfBlockWithNeitherRule_IsDefault()
    {
        Assert.Equal(FilterDropSoundEnum.Default, BlockOf().DropSound);
    }

    [Fact]
    public void DropSound_FollowsTheRuleTheBlockHas()
    {
        Assert.Equal(FilterDropSoundEnum.Disabled, BlockOf(FilterRule.FromKeyword(FilterKeywordEnum.DisableDropSound)).DropSound);
        Assert.Equal(FilterDropSoundEnum.Enabled, BlockOf(FilterRule.FromKeyword(FilterKeywordEnum.EnableDropSound)).DropSound);
    }

    [Theory]
    [InlineData(FilterDropSoundEnum.Default, null)]
    [InlineData(FilterDropSoundEnum.Disabled, FilterKeywordEnum.DisableDropSound)]
    [InlineData(FilterDropSoundEnum.Enabled, FilterKeywordEnum.EnableDropSound)]
    public void WithDropSound_LeavesExactlyTheRuleOfThatMode(FilterDropSoundEnum mode, FilterKeywordEnum? expectedKeyword)
    {
        FilterBlock start = BlockOf(FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel), FilterRule.FromKeyword(FilterKeywordEnum.DisableDropSound));

        FilterBlock result = start.WithDropSound(mode);

        List<FilterKeywordEnum> dropKeywordList = [.. result.RuleList.Select(r => r.Keyword).Where(k => k is FilterKeywordEnum.DisableDropSound or FilterKeywordEnum.EnableDropSound)];
        Assert.Equal(expectedKeyword is null ? [] : [expectedKeyword.Value], dropKeywordList);
        Assert.NotNull(result.RuleOf(FilterKeywordEnum.ItemLevel));
        Assert.Equal(mode, result.DropSound);
    }

    [Fact]
    public void WithDropSound_SameMode_KeepsTheRuleItHas()
    {
        FilterRule disable = FilterRule.FromKeyword(FilterKeywordEnum.DisableDropSound);

        FilterBlock result = BlockOf(disable).WithDropSound(FilterDropSoundEnum.Disabled);

        Assert.Same(disable, Assert.Single(result.RuleList));
    }

    #endregion -- Drop sound --

    #region -- Alert sound --

    public static TheoryData<FilterKeywordEnum> AlertSoundKeywordList =>
    [
        FilterKeywordEnum.PlayAlertSound,
        FilterKeywordEnum.PlayAlertSoundPositional,
        FilterKeywordEnum.CustomAlertSound,
        FilterKeywordEnum.CustomAlertSoundOptional
    ];

    [Fact]
    public void AlertSound_OfBlockWithNone_IsNothing()
    {
        Assert.Null(BlockOf(FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel)).AlertSound);
    }

    [Theory]
    [MemberData(nameof(AlertSoundKeywordList))]
    public void AlertSound_IsTheRuleTheBlockHas(FilterKeywordEnum keyword)
    {
        FilterRule rule = FilterRule.FromKeyword(keyword);

        Assert.Same(rule, BlockOf(rule).AlertSound);
    }

    [Theory]
    [MemberData(nameof(AlertSoundKeywordList))]
    public void WithAlertSound_LeavesExactlyOneAlertSound_OfTheKeyword(FilterKeywordEnum keyword)
    {
        FilterBlock start = BlockOf(FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel), FilterRule.FromKeyword(FilterKeywordEnum.PlayAlertSound), FilterRule.FromKeyword(FilterKeywordEnum.CustomAlertSound));

        FilterBlock result = start.WithAlertSound(keyword);

        Assert.Equal(keyword, Assert.Single(result.RuleList, r => AlertSoundKeywordSet.Contains(r.Keyword)).Keyword);
        Assert.NotNull(result.RuleOf(FilterKeywordEnum.ItemLevel));
    }

    [Fact]
    public void WithAlertSound_ToNone_RemovesEveryAlertSound()
    {
        FilterBlock result = BlockOf(FilterRule.FromKeyword(FilterKeywordEnum.PlayAlertSound), FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel)).WithAlertSound(null);

        Assert.Null(result.AlertSound);
        Assert.Single(result.RuleList);
    }

    [Fact]
    public void WithAlertSound_SameKeyword_KeepsTheRuleAndItsValue()
    {
        FilterRule sound = FilterRule.FromKeyword(FilterKeywordEnum.PlayAlertSound) is FilterRule<int> rule ? rule with { Value = 7 } : throw new InvalidOperationException();

        FilterBlock result = BlockOf(sound).WithAlertSound(FilterKeywordEnum.PlayAlertSound);

        Assert.Same(sound, Assert.Single(result.RuleList));
    }

    [Fact]
    public void WithAlertSound_ToAKeywordThatIsNoAlertSound_Throws()
    {
        Assert.Throws<ArgumentException>(() => BlockOf().WithAlertSound(FilterKeywordEnum.SetTextColor));
    }

    private static readonly HashSet<FilterKeywordEnum> AlertSoundKeywordSet = [FilterKeywordEnum.PlayAlertSound, FilterKeywordEnum.PlayAlertSoundPositional, FilterKeywordEnum.CustomAlertSound, FilterKeywordEnum.CustomAlertSoundOptional];

    #endregion -- Alert sound --
}
