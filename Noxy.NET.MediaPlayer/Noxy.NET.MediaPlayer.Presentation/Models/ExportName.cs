using System.Text.RegularExpressions;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What an exported song or set of lyrics is called, from the pattern the user chose: {title}, {artist} and {album} are replaced, and a slash makes a folder (which a zip keeps). The result is a relative path with slashes that stays inside the folder it is written to, whatever the pattern or the values hold.
public static partial class ExportName
{
    private const int MaxPartLength = 120;
    private const string ReplacementCharacter = "_";

    // What a file name cannot hold on the systems a zip is opened on, and the control characters.
    private static readonly HashSet<char> InvalidCharSet = [.. "\\/:*?\"<>|"];

    public static string Resolve(string pattern, string? title, string? artist, string? album, string extension)
    {
        string titleValue = Value(title, PresentationTexts.ExportUntitled);
        string artistValue = Value(artist, PresentationTexts.ExportUnknownArtist);
        string albumValue = Value(album, PresentationTexts.ExportUnknownAlbum);

        string resolved = PlaceholderRegex().Replace(pattern, match => match.Groups[1].Value.ToLowerInvariant() switch
        {
            "title" => titleValue,
            "artist" => artistValue,
            _ => albumValue
        });

        // Empty parts (a slash at the start or the end, two in a row) are no folders.
        List<string> partList = [.. resolved.Split(['/', '\\']).Where(x => !string.IsNullOrWhiteSpace(x))];
        if (partList.Count == 0) partList.Add(titleValue);

        for (int index = 0; index < partList.Count; index++)
        {
            bool isLast = index == partList.Count - 1;
            partList[index] = Clean(partList[index], isLast ? Math.Max(1, MaxPartLength - extension.Length) : MaxPartLength);
        }

        partList[^1] += extension;
        return string.Join('/', partList);
    }

    // The value of a placeholder: its text, or the text that stands for none. A slash in it is no folder.
    private static string Value(string? value, string none)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? none : trimmed.Replace('/', '_').Replace('\\', '_');
    }

    // One part of the path: nothing a file name cannot hold, no dots or spaces at its end, not empty, not "." or "..", and not longer than the maximum.
    private static string Clean(string part, int maxLength)
    {
        string cleaned = string.Concat(part.Trim().Select(x => InvalidCharSet.Contains(x) || char.IsControl(x) ? ReplacementCharacter : x.ToString()));
        if (cleaned.Length > maxLength) cleaned = cleaned[..maxLength];

        cleaned = cleaned.TrimEnd('.', ' ');
        return cleaned.Length == 0 ? ReplacementCharacter : cleaned;
    }

    [GeneratedRegex(@"\{(title|artist|album)\}", RegexOptions.IgnoreCase)]
    private static partial Regex PlaceholderRegex();
}
