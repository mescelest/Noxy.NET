using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A group in the library: a name and the blocks it holds, by ID. A block can be in several groups.
public record LibraryGroup : FilterEntity
{
    public string Name { get; init; } = string.Empty;

    [AllowNull]
    public IReadOnlyList<Guid> BlockIDList { get; init => field = value?.ToImmutableList() ?? ImmutableList<Guid>.Empty; } = ImmutableList<Guid>.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ItemOrigin? Origin { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ItemPublishLink? PublishLink { get; init; }

    public string ToGroupID() => $"group-{ID}";

    // This group when the block is in it already, or the place does not exist. An index past the end puts it last.
    public LibraryGroup WithBlockAdded(Guid blockID, int? index = null)
    {
        if (BlockIDList.Contains(blockID)) return this;

        ImmutableList<Guid> list = BlockIDList.ToImmutableList();

        return this with { BlockIDList = list.Insert(Math.Clamp(index ?? list.Count, 0, list.Count), blockID) };
    }

    public LibraryGroup WithBlockRemoved(Guid blockID)
    {
        return BlockIDList.Contains(blockID) ? this with { BlockIDList = [.. BlockIDList.Where(x => x != blockID)] } : this;
    }

    // This group when the block cannot be moved there: it is not in the group, the place does not exist, or it is there already.
    public LibraryGroup WithBlockMovedTo(Guid blockID, int index)
    {
        ImmutableList<Guid> list = BlockIDList.ToImmutableList();
        int current = list.IndexOf(blockID);
        if (current == -1 || current == index || index < 0 || index >= list.Count) return this;

        return this with { BlockIDList = list.RemoveAt(current).Insert(index, blockID) };
    }
}
