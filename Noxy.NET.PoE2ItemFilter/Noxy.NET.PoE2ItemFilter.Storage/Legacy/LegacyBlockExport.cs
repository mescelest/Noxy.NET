using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage.Legacy;

// A block file of the old kind: one block and the colors it uses. Block is null when the file holds something else.
internal sealed record LegacyBlockExport
{
    [JsonPropertyOrder(1)]
    public List<FilterColorExport> ColorList { get; init; } = [];

    [JsonPropertyOrder(2)]
    public FilterBlock? Block { get; init; }
}
