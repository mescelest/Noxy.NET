using System.ComponentModel;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record FilterBlock : FilterEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsShow { get; set; } = true;

    public HashSet<string> ClassList { get; } = [];
    public HashSet<BaseType> BaseTypeList { get; init; } = [];
    public IReadOnlyList<FilterRule> RuleList { get; init; } = [];

    public static FilterBlock Default => new() { Name = "New block" };

    // The rule of this keyword, or null when the block does not set it.
    public FilterRule? RuleOf(FilterKeywordEnum keyword) => RuleList.FirstOrDefault(r => r.Keyword == keyword);

    // A color of a type is set or it is not: the default is to leave it out. A color changes the rule where it is, so the order of the rules stays as it was.
    public FilterBlock WithColor(FilterKeywordEnum keyword, FilterColor? color)
    {
        FilterRule? existing = RuleOf(keyword);

        if (color is null) return existing is null ? this : this with { RuleList = [.. RuleList.Where(r => r.ID != existing.ID)] };

        if (existing is null) return this with { RuleList = [.. RuleList, new FilterRule<FilterColor?> { Keyword = keyword, Value = color }] };

        FilterRule changed = ((FilterRule<FilterColor?>)existing) with { Value = color };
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

    protected FilterBlock(FilterBlock other) : base(other)
    {
        Name = other.Name;
        IsShow = other.IsShow;
        ClassList = [.. other.ClassList];
        BaseTypeList = [.. other.BaseTypeList];
        RuleList = other.RuleList.Select(r => r with { }).ToList();
    }

    public List<FilterRule> MoveRule(Guid id, int indexNew)
    {
        List<FilterRule> list = RuleList.ToList();
        int indexOld = list.FindIndex(r => r.ID == id);
        if (indexOld == -1 || indexNew < 0 || indexNew >= list.Count || indexOld == indexNew) return list;

        FilterRule item = list[indexOld];
        list.RemoveAt(indexOld);
        list.Insert(indexNew, item);
        return list;
    }

    public List<FilterRule> RemoveRule(Guid ruleId)
    {
        return RuleList.Where(r => r.ID != ruleId).ToList();
    }
}
