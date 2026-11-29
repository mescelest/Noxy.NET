using System.Text.Json;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

// The text a table layout is kept as on this device: {"shown":["Artist",...],"width":{"Artist":300}}.
public static class TableLayoutSerializer
{
    private sealed class Stored
    {
        public List<string>? Shown { get; set; }
        public Dictionary<string, int>? Width { get; set; }
    }

    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static string ToText(TableLayout layout)
    {
        Stored stored = new()
        {
            Shown = [.. layout.ShownSet.Select(x => x.ToString())],
            Width = layout.WidthMap.ToDictionary(x => x.Key.ToString(), x => x.Value)
        };

        return JsonSerializer.Serialize(stored, Options);
    }

    // Null for text that is missing or is not a layout. A column name that is not known is left out.
    public static TableLayout? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        Stored? stored;
        try
        {
            stored = JsonSerializer.Deserialize<Stored>(text, Options);
        }
        catch (JsonException)
        {
            return null;
        }

        if (stored?.Shown is null) return null;

        HashSet<MediaFileTableColumnEnum> shownSet = [.. stored.Shown.Select(ColumnOf).OfType<MediaFileTableColumnEnum>()];
        Dictionary<MediaFileTableColumnEnum, int> widthMap = [];
        foreach ((string name, int width) in stored.Width ?? [])
        {
            if (ColumnOf(name) is { } column) widthMap[column] = width;
        }

        return new(shownSet, widthMap);
    }

    private static MediaFileTableColumnEnum? ColumnOf(string name)
    {
        return Enum.TryParse(name, out MediaFileTableColumnEnum column) && Enum.IsDefined(column) ? column : null;
    }
}
