using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage.Legacy;

// A filter file from before the library: it held its groups, blocks and colors inside it. Only read, never written.
internal sealed record LegacyFilter : FilterEntity
{
    public string Name { get; init; } = string.Empty;

    [AllowNull]
    public IReadOnlyList<LegacyGroup> GroupList { get; init => field = value?.ToImmutableList() ?? ImmutableList<LegacyGroup>.Empty; } = ImmutableList<LegacyGroup>.Empty;

    public IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> CustomColorCollection { get; init; } = new Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>();
}
