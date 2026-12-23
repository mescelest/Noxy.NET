using System.Collections.Immutable;
using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;

// What the user has to choose between, after both this device and another changed the same thing, and what has been chosen so far.
[FeatureState]
public sealed record SyncState
{
    public IReadOnlyList<MergeConflict> ConflictList { get; init; } = [];
    public ImmutableDictionary<MergeStamp, MergeChoiceEnum> ChoiceMap { get; init; } = ImmutableDictionary<MergeStamp, MergeChoiceEnum>.Empty;

    public bool IsAllAnswered => ConflictList.Count > 0 && ConflictList.All(x => ChoiceMap.ContainsKey(x.Stamp));
}
