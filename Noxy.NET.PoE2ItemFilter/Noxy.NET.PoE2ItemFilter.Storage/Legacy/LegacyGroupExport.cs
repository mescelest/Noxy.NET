using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage.Legacy;

// A group file of the old kind: the group and the colors it uses.
internal sealed record LegacyGroupExport
{
    [JsonPropertyOrder(1)]
    public List<FilterColorExport> ColorList { get; init; } = [];

    [JsonPropertyOrder(2)]
    public LegacyGroup Group { get; init; } = new();
}
