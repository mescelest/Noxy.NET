using System.Globalization;
using System.Text.Json;

namespace Noxy.NET.MusicTool.Models;

public record SongMetadata(string Title, IReadOnlyList<string> ArtistList, string? Album, int? Year, int? TrackNumber, IReadOnlyList<string> GenreList)
{
    private const int NameLengthMaximum = 180;

    private const string SuffixTopic = " - Topic";

    // A fixed list: Path.GetInvalidFileNameChars differs by platform.
    private const string CharactersNotAllowed = "\\/:*?\"<>|";

    private static readonly HashSet<string> ReservedNameList =
    [
        with(StringComparer.OrdinalIgnoreCase),
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    ];

    public string FileName
    {
        get
        {
            string name = ArtistList.Count == 0 ? Title : $"{string.Join(", ", ArtistList)} - {Title}";
            name = new([.. name.Select(c => char.IsControl(c) || CharactersNotAllowed.Contains(c) ? '_' : c)]);
            if (name.Length > NameLengthMaximum) name = name[..NameLengthMaximum];
            name = name.Trim().TrimEnd('.', ' ');
            if (name.Length == 0 || ReservedNameList.Contains(name)) name = "_" + name;

            return name + ".mp3";
        }
    }

    // From the information file the tool writes next to a song.
    public static SongMetadata FromJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        string title = Text(root, "track") ?? Text(root, "title") ?? Text(root, "id") ?? throw new JsonException("The information file has no title and no id.");

        IReadOnlyList<string> artistList = TextList(root, "artists");
        if (artistList.Count == 0 && (Text(root, "artist") ?? WithoutTopic(Text(root, "uploader"))) is { } artist) artistList = [artist];

        IReadOnlyList<string> genreList = TextList(root, "genres");
        if (genreList.Count == 0 && Text(root, "genre") is { } genre) genreList = [genre];

        return new(title, artistList, Text(root, "album"), Number(root, "release_year") ?? YearOfDate(Text(root, "upload_date")), Number(root, "track_number"), genreList);
    }

    private static string? Text(JsonElement root, string name)
    {
        return root.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString() : null;
    }

    private static IReadOnlyList<string> TextList(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Array) return [];

        return [.. value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!).Where(text => !string.IsNullOrWhiteSpace(text))];
    }

    private static int? Number(JsonElement root, string name)
    {
        return root.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number : null;
    }

    private static string? WithoutTopic(string? uploader)
    {
        return uploader?.EndsWith(SuffixTopic, StringComparison.Ordinal) == true ? uploader[..^SuffixTopic.Length] : uploader;
    }

    // The date is written as 20150317.
    private static int? YearOfDate(string? date)
    {
        return date is { Length: >= 4 } && int.TryParse(date[..4], NumberStyles.None, CultureInfo.InvariantCulture, out int year) ? year : null;
    }
}
