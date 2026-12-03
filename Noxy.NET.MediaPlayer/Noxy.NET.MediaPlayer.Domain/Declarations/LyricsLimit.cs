namespace Noxy.NET.MediaPlayer.Domain.Declarations;

// How much text one set of lyrics can hold: far more than any real one. The column, the editor's save and the size of an uploaded file all use it, so they cannot drift apart.
public static class LyricsLimit
{
    public const int MaxTextLength = 512 * 1024;
}
