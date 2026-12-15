using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A filter: a name and an ordered list of the groups it uses.
public record Filter : FilterEntity
{
    public string Name { get; init; } = string.Empty;

    [AllowNull]
    public IReadOnlyList<FilterGroupRef> GroupRefList { get; init => field = value?.ToImmutableList() ?? ImmutableList<FilterGroupRef>.Empty; } = ImmutableList<FilterGroupRef>.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ItemOrigin? Origin { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ItemPublishLink? PublishLink { get; init; }

    public bool Uses(Guid groupID) => GroupRefList.Any(x => x.GroupID == groupID);

    // This filter when the group is in it already, or the place does not exist. An index past the end puts it last.
    public Filter WithGroupAdded(Guid groupID, int? index = null) => WithGroupRefAdded(new FilterGroupRef { GroupID = groupID }, index);

    public Filter WithGroupRefAdded(FilterGroupRef groupRef, int? index = null)
    {
        if (Uses(groupRef.GroupID)) return this;

        ImmutableList<FilterGroupRef> list = GroupRefList.ToImmutableList();

        return this with { GroupRefList = list.Insert(Math.Clamp(index ?? list.Count, 0, list.Count), groupRef) };
    }

    public Filter WithGroupRemoved(Guid groupID)
    {
        return Uses(groupID) ? this with { GroupRefList = [.. GroupRefList.Where(x => x.GroupID != groupID)] } : this;
    }

    public Filter WithGroupEnabled(Guid groupID, bool isEnabled)
    {
        FilterGroupRef? groupRef = GroupRefList.FirstOrDefault(x => x.GroupID == groupID);
        if (groupRef is null || groupRef.IsEnabled == isEnabled) return this;

        return this with { GroupRefList = [.. GroupRefList.Select(x => ReferenceEquals(x, groupRef) ? x with { IsEnabled = isEnabled } : x)] };
    }

    // This filter when the group cannot be moved there: it is not in the filter, the place does not exist, or it is there already.
    public Filter WithGroupMovedTo(Guid groupID, int index)
    {
        ImmutableList<FilterGroupRef> list = GroupRefList.ToImmutableList();
        int current = list.FindIndex(x => x.GroupID == groupID);
        if (current == -1 || current == index || index < 0 || index >= list.Count) return this;

        return this with { GroupRefList = list.RemoveAt(current).Insert(index, list[current]) };
    }

    // The group of this place replaced by another one, with the same state. This filter when it does not use the old one or already uses the new one.
    public Filter WithGroupReplaced(Guid groupID, Guid newGroupID)
    {
        if (!Uses(groupID) || Uses(newGroupID)) return this;

        return this with { GroupRefList = [.. GroupRefList.Select(x => x.GroupID == groupID ? x with { GroupID = newGroupID } : x)] };
    }
}
