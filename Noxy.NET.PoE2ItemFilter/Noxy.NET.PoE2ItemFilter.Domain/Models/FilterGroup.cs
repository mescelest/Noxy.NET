using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record FilterGroup : FilterEntity
{
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<FilterBlock> BlockList { get; init => field = value?.ToImmutableList() ?? ImmutableList<FilterBlock>.Empty; } = ImmutableList<FilterBlock>.Empty;

    public static FilterGroup Default => new() { Name = "New group", BlockList = [FilterBlock.Default] };

    [JsonIgnore]
    public int BlockCount => BlockList.Count;

    [JsonIgnore]
    public int RuleCount => BlockList.Sum(b => b.RuleCount);

    [JsonIgnore]
    public int ShowCount => BlockList.Count(b => b.IsShow);

    [JsonIgnore]
    public int HideCount => BlockList.Count(b => !b.IsShow);

    // An item that several blocks use counts once.
    [JsonIgnore]
    public int OutdatedCount => BlockList.SelectMany(b => b.BaseTypeList).Distinct().Count(x => x.IsOutdated);

    // The block a group page edits: the one asked for, or else the first, so the editor is not empty while there is a block.
    public FilterBlock? BlockOrFirst(Guid? blockId)
    {
        return BlockList.FirstOrDefault(b => b.ID == blockId) ?? BlockList.FirstOrDefault();
    }

    public string ToGroupID()
    {
        return $"group-{ID}";
    }

    // This group when it has no such block, or the change leaves the block as it is.
    public FilterGroup WithBlock(Guid blockID, Func<FilterBlock, FilterBlock> change)
    {
        if (BlockList.FirstOrDefault(x => x.ID == blockID) is not { } block) return this;

        FilterBlock changed = change(block);

        return ReferenceEquals(changed, block) ? this : this with { BlockList = [.. BlockList.Select(x => ReferenceEquals(x, block) ? changed : x)] };
    }

    // This group when the block cannot be moved there: no such block or place, or it is there already.
    public FilterGroup WithBlockMovedTo(Guid blockID, int index)
    {
        ImmutableList<FilterBlock> list = BlockList.ToImmutableList();
        int current = list.FindIndex(x => x.ID == blockID);
        if (current == -1 || current == index || index < 0 || index >= list.Count) return this;

        return this with { BlockList = list.RemoveAt(current).Insert(index, list[current]) };
    }

    // The same group under new IDs, down to its rules: the screen tells them apart by ID.
    public FilterGroup CopyWithNewIDs() => this with { ID = Guid.NewGuid(), BlockList = [.. BlockList.Select(x => x.CopyWithNewIDs())] };
}
