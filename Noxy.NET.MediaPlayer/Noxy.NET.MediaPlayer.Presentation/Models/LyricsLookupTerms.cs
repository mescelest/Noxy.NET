using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the online lyrics lookup is asked for: the three fields of the dialog.
public record LyricsLookupTerms(string? Title, string? Artist, string? Album)
{
    // No terms at all: what the dialog opens with from the lyrics list.
    public static LyricsLookupTerms None { get; } = new(null, null, null);

    // Nothing to search by: the source needs a title or an artist, an album alone is not enough.
    public bool IsEmpty => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Artist);

    public static LyricsLookupTerms From(ResponseMediaFile song)
    {
        return new LyricsLookupTerms(song.Title, song.Artist, song.Album).Trimmed();
    }

    public static LyricsLookupTerms From(LyricsDraft draft)
    {
        return new LyricsLookupTerms(draft.Title, draft.Artist, draft.Album).Trimmed();
    }

    // Each term trimmed; a blank one is none.
    public LyricsLookupTerms Trimmed()
    {
        return new(Blank(Title), Blank(Artist), Blank(Album));
    }

    // The terms with a blank one taken from the match, so lyrics saved from a search have a name even when only a title was typed.
    public LyricsLookupTerms FilledFrom(ResponseLyricsLookup candidate)
    {
        return new(Blank(Title) ?? candidate.Title, Blank(Artist) ?? candidate.Artist, Blank(Album) ?? candidate.Album);
    }

    private static string? Blank(string? value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? null : trimmed;
    }
}
