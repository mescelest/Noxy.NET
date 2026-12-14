using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record Filter : FilterEntity
{
    [JsonPropertyOrder(1)]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyOrder(3)]
    public IReadOnlyList<FilterGroup> GroupList { get; init => field = value?.ToImmutableList() ?? ImmutableList<FilterGroup>.Empty; } = ImmutableList<FilterGroup>.Empty;

    [JsonPropertyOrder(2)]
    public IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> CustomColorCollection { get; init => field = ColorCollection.Of(value); } = ColorCollection.Of(new Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>
    {
        { FilterColorTypeEnum.Text, [] },
        { FilterColorTypeEnum.Border, [] },
        { FilterColorTypeEnum.Background, [] }
    });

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

    // The stored list itself: it cannot be written to.
    public IReadOnlyList<FilterColor> GetColorList(FilterColorTypeEnum type)
    {
        return CustomColorCollection.GetValueOrDefault(type, ImmutableList<FilterColor>.Empty);
    }

    // The filter with these as its colors of the type. The other types, and the order of the types, stay as they are.
    public Filter WithColorList(FilterColorTypeEnum type, IEnumerable<FilterColor> colorList)
    {
        Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> collection = new(CustomColorCollection) { [type] = colorList.ToImmutableList() };

        return this with { CustomColorCollection = collection };
    }

    // This filter when it has no such group, or the change leaves the group as it is.
    public Filter WithGroup(Guid groupID, Func<FilterGroup, FilterGroup> change)
    {
        if (GroupList.FirstOrDefault(x => x.ID == groupID) is not { } group) return this;

        FilterGroup changed = change(group);

        return ReferenceEquals(changed, group) ? this : this with { GroupList = [.. GroupList.Select(x => ReferenceEquals(x, group) ? changed : x)] };
    }

    // This filter when the group cannot be moved there: no such group or place, or it is there already.
    public Filter WithGroupMovedTo(Guid groupID, int index)
    {
        ImmutableList<FilterGroup> list = GroupList.ToImmutableList();
        int current = list.FindIndex(x => x.ID == groupID);
        if (current == -1 || current == index || index < 0 || index >= list.Count) return this;

        return this with { GroupList = list.RemoveAt(current).Insert(index, list[current]) };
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

    // A dictionary of its own that cannot be written to, in the order it was given: the compiled filter lists the color types in that order.
    private sealed class ColorCollection : ReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>
    {
        private ColorCollection(Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> map) : base(map) { }

        public static ColorCollection Of(IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>? source)
        {
            if (source is ColorCollection collection) return collection;

            return new(source?.ToDictionary(x => x.Key, IReadOnlyList<FilterColor> (x) => x.Value?.ToImmutableList() ?? ImmutableList<FilterColor>.Empty) ?? []);
        }
    }
}
