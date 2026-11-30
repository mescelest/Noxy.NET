using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class LyricsKeyTest
{
    private readonly NameKeyService _nameKey = new();

    [Fact]
    public void Build_IgnoresCaseAndSurroundingWhitespace()
    {
        Assert.Equal(LyricsKey.Build(_nameKey, "Song", "Album", "Artist"), LyricsKey.Build(_nameKey, "  sONG ", "ALBUM", " artist  "));
    }

    [Fact]
    public void Build_NoAlbumAndNoArtist_IsAKeyOfItsOwn()
    {
        string none = LyricsKey.Build(_nameKey, "Intro", null, null);

        Assert.NotEqual(none, LyricsKey.Build(_nameKey, "Intro", "Album", null));
        Assert.NotEqual(none, LyricsKey.Build(_nameKey, "Intro", null, "Artist"));
        Assert.Equal(none, LyricsKey.Build(_nameKey, "Intro", "  ", ""));
    }

    [Fact]
    public void Build_DifferentArtist_DifferentKey()
    {
        Assert.NotEqual(LyricsKey.Build(_nameKey, "Intro", "Hits", "A"), LyricsKey.Build(_nameKey, "Intro", "Hits", "B"));
    }

    [Fact]
    public void Build_APipeInAPart_DoesNotMakePartsSlideIntoEachOther()
    {
        Assert.NotEqual(LyricsKey.Build(_nameKey, "a|b", "c", null), LyricsKey.Build(_nameKey, "a", "b|c", null));
    }
}
