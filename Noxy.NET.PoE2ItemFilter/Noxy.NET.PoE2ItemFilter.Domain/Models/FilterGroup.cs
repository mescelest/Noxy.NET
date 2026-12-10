using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record FilterGroup : FilterEntity
{
    public string Name { get; set; } = string.Empty;
    public IReadOnlyList<FilterBlock> BlockList { get; set; } = [];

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

    protected FilterGroup(FilterGroup other) : base(other)
    {
        Name = other.Name;
        BlockList = other.BlockList.Select(b => b with { }).ToList();
    }

    // The block a group page edits: the one asked for, or else the first, so the editor is not empty while there is a block.
    public FilterBlock? BlockOrFirst(Guid? blockId)
    {
        return BlockList.FirstOrDefault(b => b.ID == blockId) ?? BlockList.FirstOrDefault();
    }

    public string ToGroupID()
    {
        return $"group-{ID}";
    }

    public List<FilterBlock> AddBlock(FilterBlock newBlock)
    {
        return [.. BlockList, newBlock];
    }

    public List<FilterBlock> RemoveBlock(Guid blockId)
    {
        return BlockList.Where(b => b.ID != blockId).ToList();
    }

    public bool TryReplaceBlock(FilterBlock block, [NotNullWhen(true)] out List<FilterBlock>? result)
    {
        result = null;

        if (BlockList.All(b => b.ID != block.ID)) return false;
        result = [.. BlockList.Select(b => b.ID == block.ID ? block : b)];

        return true;
    }
}
