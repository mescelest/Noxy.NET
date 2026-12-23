namespace Noxy.NET.MediaPlayer.Presentation.Models;

// Which of the three fields of the online lyrics lookup are searched by.
public record LyricsLookupFields(bool IsTitle, bool IsArtist, bool IsAlbum)
{
    private const char On = '1';
    private const char Off = '0';

    public static LyricsLookupFields Default { get; } = new(true, false, false);

    // The source ignores an album without a title.
    public bool IsAlbumAvailable => IsTitle;

    // The terms as they are searched for: one that is off is none.
    public LyricsLookupTerms Apply(LyricsLookupTerms terms)
    {
        return new(IsTitle ? terms.Title : null, IsArtist ? terms.Artist : null, IsAlbum && IsAlbumAvailable ? terms.Album : null);
    }

    // One character each for title, artist and album.
    public string ToText() => new([CharOf(IsTitle), CharOf(IsArtist), CharOf(IsAlbum)]);

    public static LyricsLookupFields Parse(string? text)
    {
        if (text is not { Length: 3 } || text.Any(x => x is not (On or Off))) return Default;

        return new(text[0] == On, text[1] == On, text[2] == On);
    }

    private static char CharOf(bool isOn) => isOn ? On : Off;
}
