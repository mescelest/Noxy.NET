using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// What couples a song to its lyrics: the title, the album and the first artist, each keyed like other names, so case and spacing do not matter.
public static class LyricsKey
{
    // The name key keeps a pipe, so a character that can never come out of it keeps the parts apart.
    private const char PartSeparator = '\u001F';

    // A missing album or artist is an empty part, so "no album" is a key of its own.
    public static string Build(INameKeyService serviceNameKey, string title, string? album, string? artist)
    {
        return string.Join(PartSeparator, serviceNameKey.GetKey(title), serviceNameKey.GetKey(album ?? string.Empty), serviceNameKey.GetKey(artist ?? string.Empty));
    }
}
