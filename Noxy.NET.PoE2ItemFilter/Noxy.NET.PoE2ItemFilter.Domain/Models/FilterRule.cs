using System.ComponentModel;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FilterRule), nameof(FilterRule))]
[JsonDerivedType(typeof(FilterRule<bool>), nameof(Boolean))]
[JsonDerivedType(typeof(FilterRule<int>), nameof(Int32))]
[JsonDerivedType(typeof(FilterRule<string>), nameof(String))]
// The kind of color rule files had before the library: it holds the color itself. It is only read (the legacy reader turns it into a ref); nothing makes one.
[JsonDerivedType(typeof(FilterRule<FilterColor?>), nameof(FilterColor))]
[JsonDerivedType(typeof(FilterRule<FilterColorRef?>), nameof(FilterColorRef))]
[JsonDerivedType(typeof(FilterRule<FilterFontSize>), nameof(FilterFontSize))]
[JsonDerivedType(typeof(FilterRule<FilterBeamEffect?>), nameof(FilterBeamEffect))]
[JsonDerivedType(typeof(FilterRule<FilterMinimapIcon?>), nameof(FilterMinimapIcon))]
[JsonDerivedType(typeof(FilterRule<FilterComparatorRarity?>), nameof(FilterComparatorRarity))]
[JsonDerivedType(typeof(FilterRule<FilterComparatorInt?>), nameof(FilterComparatorInt))]
public record FilterRule : FilterEntity
{
    public FilterKeywordEnum Keyword { get; init; }

    // A rule is made by its keyword: the editor chooses its control by the type, which a bare FilterRule would not have.
    public static FilterRule Default => FromKeyword(FilterKeywordEnum.SetTextColor);

    public static FilterRule DefaultCondition => FromKeyword(FilterKeywordEnum.ItemLevel);

    public virtual string ValueAsString() => string.Empty;

    public string ToFilterLine() => $"{Keyword} {ValueAsString()}".Trim();

    public static FilterRule FromKeyword(FilterKeywordEnum keyword)
    {
        return keyword switch
        {
            FilterKeywordEnum.DisableDropSound or FilterKeywordEnum.EnableDropSound =>
                new() { Keyword = keyword },

            FilterKeywordEnum.AlwaysShow
                or FilterKeywordEnum.Mirrored
                or FilterKeywordEnum.Corrupted
                or FilterKeywordEnum.FracturedItem
                or FilterKeywordEnum.Identified
                or FilterKeywordEnum.IsVaalUnique
                or FilterKeywordEnum.TwiceCorrupted =>
                new FilterRule<bool> { Keyword = keyword, Value = true },

            FilterKeywordEnum.SetTextColor =>
                new FilterRule<FilterColorRef?> { Keyword = keyword, Value = null },

            FilterKeywordEnum.SetBorderColor =>
                new FilterRule<FilterColorRef?> { Keyword = keyword, Value = null },

            FilterKeywordEnum.SetBackgroundColor =>
                new FilterRule<FilterColorRef?> { Keyword = keyword, Value = null },

            FilterKeywordEnum.SetFontSize =>
                new FilterRule<FilterFontSize> { Keyword = keyword, Value = new(32) },

            FilterKeywordEnum.PlayEffect =>
                new FilterRule<FilterBeamEffect?> { Keyword = keyword, Value = new(FilterColorNameEnum.Red) },

            FilterKeywordEnum.MinimapIcon =>
                new FilterRule<FilterMinimapIcon?> { Keyword = keyword, Value = new(FilterColorNameEnum.Red, FilterIconSizeEnum.Small, FilterIconShapeEnum.Circle) },

            FilterKeywordEnum.PlayAlertSound
                or FilterKeywordEnum.PlayAlertSoundPositional =>
                new FilterRule<int> { Keyword = keyword, Value = 1 },

            FilterKeywordEnum.CustomAlertSound
                or FilterKeywordEnum.CustomAlertSoundOptional =>
                new FilterRule<string> { Keyword = keyword, Value = string.Empty },

            FilterKeywordEnum.Rarity =>
                new FilterRule<FilterComparatorRarity?> { Keyword = keyword, Value = new() },

            FilterKeywordEnum.AreaLevel
                or FilterKeywordEnum.DropLevel
                or FilterKeywordEnum.ItemLevel
                or FilterKeywordEnum.WaystoneTier
                or FilterKeywordEnum.GemLevel
                or FilterKeywordEnum.BaseArmour
                or FilterKeywordEnum.BaseEnergyShield
                or FilterKeywordEnum.BaseEvasion
                or FilterKeywordEnum.BaseWard
                or FilterKeywordEnum.Height
                or FilterKeywordEnum.Width
                or FilterKeywordEnum.Quality
                or FilterKeywordEnum.Sockets
                or FilterKeywordEnum.StackSize
                => new FilterRule<FilterComparatorInt?> { Keyword = keyword, Value = new() },

            _ => throw new InvalidEnumArgumentException(nameof(keyword), (int)keyword, typeof(FilterKeywordEnum))
        };
    }
}

public record FilterRule<T> : FilterRule
{
    public required T Value { get; init; }

    public override string ValueAsString() => Value switch
    {
        null => string.Empty,
        bool x => x ? bool.TrueString : bool.FalseString,
        int x => x.ToString(),
        string x => x,
        FilterColor x => x.ToString(),
        FilterColorRef x => x.ColorID.ToString(),
        FilterBeamEffect x => x.ToString(),
        FilterComparatorInt x => x.ToString(),
        FilterComparatorRarity r => r.ToString(),
        FilterMinimapIcon x => x.ToString(),
        FilterFontSize x => x.ToString(),
        _ => throw new InvalidOperationException($"Type {typeof(T).Name} is missing a serialization case.")
    };
}
