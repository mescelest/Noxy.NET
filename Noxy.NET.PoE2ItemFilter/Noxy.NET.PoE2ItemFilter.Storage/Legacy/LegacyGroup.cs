using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage.Legacy;

// A group of the old files, holding its blocks.
internal sealed record LegacyGroup : FilterEntity
{
    public string Name { get; init; } = string.Empty;

    [AllowNull]
    public IReadOnlyList<FilterBlock> BlockList { get; init => field = value?.ToImmutableList() ?? ImmutableList<FilterBlock>.Empty; } = ImmutableList<FilterBlock>.Empty;
}
