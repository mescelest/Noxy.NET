using System.Text.Json.Serialization;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A library item with everything it needs, as it is written to a file or published: the colors, blocks and groups below it and, for a filter, the filter.
// Every list is in dependency order: a color before the blocks that use it, a block before the groups that hold it.
public record LibraryExport
{
    [JsonPropertyOrder(1)]
    public List<FilterColorExport> ColorList { get; init; } = [];

    // The property that tells a file of this kind from the old filter, group and block files.
    [JsonPropertyOrder(2)]
    public List<FilterBlock> BlockList { get; init; } = [];

    [JsonPropertyOrder(3)]
    public List<LibraryGroup> GroupList { get; init; } = [];

    [JsonPropertyOrder(4)]
    public Filter? Filter { get; init; }

    [JsonIgnore]
    public bool IsEmpty => ColorList.Count == 0 && BlockList.Count == 0 && GroupList.Count == 0 && Filter is null;
}
