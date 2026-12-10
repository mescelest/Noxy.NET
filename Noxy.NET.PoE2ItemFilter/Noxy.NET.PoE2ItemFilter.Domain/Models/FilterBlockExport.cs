using System.Text.Json.Serialization;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A single block in a file, with the colors it uses.
public record FilterBlockExport
{
    [JsonPropertyOrder(1)]
    public List<FilterColorExport> ColorList { get; init; } = [];

    // Null when the file holds something else.
    [JsonPropertyOrder(2)]
    public FilterBlock? Block { get; init; }

    public FilterBlockExport(FilterBlock block, List<FilterColorExport> colorList)
    {
        Block = block;
        ColorList = colorList;
    }

    [JsonConstructor]
    public FilterBlockExport() { }
}
