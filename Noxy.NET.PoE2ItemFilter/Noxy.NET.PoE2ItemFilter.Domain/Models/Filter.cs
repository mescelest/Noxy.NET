using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record Filter : FilterEntity
{
    [JsonPropertyOrder(1)]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyOrder(3)]
    public List<FilterGroup> GroupList { get; set; } = [];

    [JsonPropertyOrder(2)]
    public Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> CustomColorCollection { get; set; } = new()
    {
        { FilterColorTypeEnum.Text, [] },
        { FilterColorTypeEnum.Border, [] },
        { FilterColorTypeEnum.Background, [] }
    };

    // An item that several blocks use counts once.
    [JsonIgnore]
    public int OutdatedCount => GroupList.SelectMany(g => g.BlockList).SelectMany(b => b.BaseTypeList).Distinct().Count(x => x.IsOutdated);

    // The first block, in the order they are shown, that uses a base type the game no longer has.
    public (Guid GroupID, Guid BlockID)? FirstOutdated()
    {
        foreach (FilterGroup group in GroupList)
        {
            FilterBlock? block = group.BlockList.FirstOrDefault(b => b.OutdatedCount > 0);
            if (block is not null) return (group.ID, block.ID);
        }

        return null;
    }

    protected Filter(Filter other) : base(other)
    {
        Name = other.Name;
        GroupList = other.GroupList.Select(g => g with { }).ToList();
        CustomColorCollection = other.CustomColorCollection.ToDictionary(kvp => kvp.Key, IReadOnlyList<FilterColor> (kvp) => kvp.Value.Select(c => c with { }).ToList());
    }

    public List<FilterColor> GetColorList(FilterColorTypeEnum type)
    {
        return CustomColorCollection.GetValueOrDefault(type, []).ToList();
    }

    public bool TryGetColor(FilterColorTypeEnum type, string? idString, [NotNullWhen(true)] out FilterColor? color)
    {
        color = Guid.TryParse(idString, out Guid targetId) ? GetColorList(type).FirstOrDefault(c => c.ID == targetId) : null;
        return color != null;
    }

    public bool TryGetGroup(Guid groupId, [NotNullWhen(true)] out FilterGroup? group)
    {
        group = GroupList.FirstOrDefault(g => g.ID == groupId);
        return group != null;
    }

    public bool TryGetBlock(Guid groupId, Guid blockId, [NotNullWhen(true)] out FilterGroup? group, [NotNullWhen(true)] out FilterBlock? block)
    {
        block = TryGetGroup(groupId, out group) ? group.BlockList.FirstOrDefault(b => b.ID == blockId) : null;
        return block != null;
    }
}
