using System.Globalization;
using System.Text;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the user typed, folded so that case and accents do not matter. Matching is plain string comparison, never a regular expression, so any character is searched literally.
public sealed record SearchQuery(string Folded, List<string> WordList)
{
    public bool IsBlank => WordList.Count == 0;

    public static SearchQuery Parse(string? text)
    {
        string folded = Fold(text?.Trim() ?? string.Empty);
        List<string> wordList = [.. folded.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

        return new(string.Join(' ', wordList), wordList);
    }

    // 0 when the name starts with the query, 1 when the name holds every word, 2 when the name and the detail together hold every word, otherwise null.
    public int? Rank(string name, string? detail)
    {
        if (IsBlank) return null;

        string foldedName = Fold(name);
        if (foldedName.StartsWith(Folded, StringComparison.Ordinal)) return 0;
        if (WordList.All(foldedName.Contains)) return 1;

        string foldedAll = $"{foldedName} {Fold(detail ?? string.Empty)}";

        return WordList.All(foldedAll.Contains) ? 2 : null;
    }

    private static string Fold(string text)
    {
        StringBuilder builder = new(text.Length);
        foreach (char character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark) builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
