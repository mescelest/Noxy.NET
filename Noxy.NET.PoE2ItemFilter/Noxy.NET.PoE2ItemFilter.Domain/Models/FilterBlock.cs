using System.Collections.Immutable;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record FilterBlock : FilterEntity
{
    public string Name { get; init; } = string.Empty;
    public bool IsShow { get; init; } = true;

    public IReadOnlyList<string> ClassList { get; init => field = WithoutDuplicates(value); } = ImmutableList<string>.Empty;
    public IReadOnlyList<BaseType> BaseTypeList { get; init => field = WithoutDuplicates(value); } = ImmutableList<BaseType>.Empty;

    [AllowNull]
    public IReadOnlyList<FilterRule> RuleList { get; init => field = value?.ToImmutableList() ?? ImmutableList<FilterRule>.Empty; } = ImmutableList<FilterRule>.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ItemOrigin? Origin { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ItemPublishLink? PublishLink { get; init; }

    public static FilterBlock Default => new() { Name = "New block" };

    // The rule of this keyword, or null when the block does not set it.
    public FilterRule? RuleOf(FilterKeywordEnum keyword) => RuleList.FirstOrDefault(r => r.Keyword == keyword);

    // A color of a type is set or it is not: the default is to leave it out. The rule holds the color's ID, so the color is edited in the library.
    public FilterBlock WithColor(FilterKeywordEnum keyword, FilterColor? color) => WithColorRef(keyword, color?.ID);

    // The library color the rule of this keyword points at, or null when the block does not set it.
    public Guid? ColorIDOf(FilterKeywordEnum keyword) => (RuleOf(keyword) as FilterRule<FilterColorRef?>)?.Value?.ColorID;

    // Like WithColor, for a rule that holds the ID of a library color. Null leaves the color out.
    public FilterBlock WithColorRef(FilterKeywordEnum keyword, Guid? colorID)
    {
        FilterRule? existing = RuleOf(keyword);

        if (colorID is null) return existing is null ? this : this with { RuleList = [.. RuleList.Where(r => r.ID != existing.ID)] };

        FilterColorRef value = new(colorID.Value);

        if (existing is null) return this with { RuleList = [.. RuleList, new FilterRule<FilterColorRef?> { Keyword = keyword, Value = value }] };

        if (((FilterRule<FilterColorRef?>)existing).Value == value) return this;

        FilterRule changed = ((FilterRule<FilterColorRef?>)existing) with { Value = value };
        return this with { RuleList = [.. RuleList.Select(r => r.ID == existing.ID ? changed : r)] };
    }

    // Rules that cannot be there together: a block has one say in each.
    private static readonly HashSet<FilterKeywordEnum> DropSoundKeywordSet = [FilterKeywordEnum.DisableDropSound, FilterKeywordEnum.EnableDropSound];

    private static readonly HashSet<FilterKeywordEnum> AlertSoundKeywordSet =
    [
        FilterKeywordEnum.PlayAlertSound,
        FilterKeywordEnum.PlayAlertSoundPositional,
        FilterKeywordEnum.CustomAlertSound,
        FilterKeywordEnum.CustomAlertSoundOptional
    ];

    // The block's say in the drop sound; if the rules disagree (both are there), the one that comes last is what the block ends with.
    [JsonIgnore]
    public FilterDropSoundEnum DropSound
    {
        get
        {
            FilterKeywordEnum? last = LastOf(DropSoundKeywordSet)?.Keyword;

            return last switch
            {
                FilterKeywordEnum.DisableDropSound => FilterDropSoundEnum.Disabled,
                FilterKeywordEnum.EnableDropSound => FilterDropSoundEnum.Enabled,
                null => FilterDropSoundEnum.Default,
                _ => throw new InvalidOperationException($"{last} is not a drop sound rule.")
            };
        }
    }

    // Leaves exactly the rule of the mode (none for Default), so the block cannot hold both.
    public FilterBlock WithDropSound(FilterDropSoundEnum mode)
    {
        return mode switch
        {
            FilterDropSoundEnum.Default => WithOnly(DropSoundKeywordSet, null),
            FilterDropSoundEnum.Disabled => WithOnly(DropSoundKeywordSet, FilterKeywordEnum.DisableDropSound),
            FilterDropSoundEnum.Enabled => WithOnly(DropSoundKeywordSet, FilterKeywordEnum.EnableDropSound),
            _ => throw new InvalidEnumArgumentException(nameof(mode), (int)mode, typeof(FilterDropSoundEnum))
        };
    }

    // The alert sound the block has (a built-in one, or a file), or null; if there are more than one, the one that comes last.
    [JsonIgnore]
    public FilterRule? AlertSound => LastOf(AlertSoundKeywordSet);

    // Leaves exactly one alert sound, of that keyword, or none for null. A keyword the block has already is kept as it is, with its value.
    public FilterBlock WithAlertSound(FilterKeywordEnum? keyword)
    {
        if (keyword is not null && !AlertSoundKeywordSet.Contains(keyword.Value)) throw new ArgumentException($"{keyword} is not an alert sound.", nameof(keyword));

        return WithOnly(AlertSoundKeywordSet, keyword);
    }

    private FilterRule? LastOf(HashSet<FilterKeywordEnum> keywordSet) => RuleList.LastOrDefault(r => keywordSet.Contains(r.Keyword));

    // The block with exactly one rule of the set: the chosen keyword's (the one it has, or a new one at the end), or none.
    private FilterBlock WithOnly(HashSet<FilterKeywordEnum> keywordSet, FilterKeywordEnum? keyword)
    {
        List<FilterRule> inSet = [.. RuleList.Where(r => keywordSet.Contains(r.Keyword))];

        if (keyword is null) return inSet.Count == 0 ? this : this with { RuleList = [.. RuleList.Where(r => !keywordSet.Contains(r.Keyword))] };
        if (inSet.Count == 1 && inSet[0].Keyword == keyword) return this;

        FilterRule kept = inSet.LastOrDefault(r => r.Keyword == keyword) ?? FilterRule.FromKeyword(keyword.Value);

        return this with { RuleList = [.. RuleList.Where(r => !keywordSet.Contains(r.Keyword)), kept] };
    }

    [JsonIgnore]
    public int RuleCount => RuleList.Count;

    [JsonIgnore]
    public int StylingRuleCount => RuleList.Count(r => r.Keyword.IsStyling);

    [JsonIgnore]
    public int ConditionRuleCount => RuleList.Count(r => !r.Keyword.IsStyling);

    [JsonIgnore]
    public int BaseTypeCount => BaseTypeList.Count;

    // How many of its base types the game no longer has.
    [JsonIgnore]
    public int OutdatedCount => BaseTypeList.Count(x => x.IsOutdated);

    // The list in the order given, each item once. Not a hash set: its order would be its own.
    private static ImmutableList<T> WithoutDuplicates<T>(IReadOnlyList<T>? value)
    {
        if (value is null) return ImmutableList<T>.Empty;
        if (value is ImmutableList<T> list && list.Distinct().Count() == list.Count) return list;

        return [.. value.Distinct()];
    }

    // The same block under new IDs, its rules too.
    public FilterBlock CopyWithNewIDs() => this with { ID = Guid.NewGuid(), RuleList = [.. RuleList.Select(x => x with { ID = Guid.NewGuid() })] };

    // This block when it has no such rule, or the change leaves the rule as it is.
    public FilterBlock WithRule(Guid ruleID, Func<FilterRule, FilterRule> change)
    {
        if (RuleList.FirstOrDefault(x => x.ID == ruleID) is not { } rule) return this;

        FilterRule changed = change(rule);

        return ReferenceEquals(changed, rule) ? this : this with { RuleList = [.. RuleList.Select(x => ReferenceEquals(x, rule) ? changed : x)] };
    }

    // The rule takes the place of the target. This block when either is not in it, or they are the same one.
    public FilterBlock WithRuleMovedTo(Guid ruleID, Guid targetRuleID)
    {
        ImmutableList<FilterRule> list = RuleList.ToImmutableList();
        int current = list.FindIndex(x => x.ID == ruleID);
        int target = list.FindIndex(x => x.ID == targetRuleID);
        if (current == -1 || target == -1 || current == target) return this;

        return this with { RuleList = list.RemoveAt(current).Insert(target, list[current]) };
    }

    public FilterBlock RemoveRule(Guid ruleID)
    {
        return RuleList.All(x => x.ID != ruleID) ? this : this with { RuleList = [.. RuleList.Where(x => x.ID != ruleID)] };
    }
}
