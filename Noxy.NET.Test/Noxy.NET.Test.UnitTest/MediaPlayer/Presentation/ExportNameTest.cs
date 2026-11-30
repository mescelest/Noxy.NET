using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ExportNameTest
{
    [Theory]
    [InlineData("{title}", "Song.mp3")]
    [InlineData("{artist} - {title}", "Artist - Song.mp3")]
    [InlineData("{Title}", "Song.mp3")]
    [InlineData("{ARTIST}/{ALBUM}/{tItLe}", "Artist/Album/Song.mp3")]
    [InlineData("{album}: {title} ({artist})", "Album_ Song (Artist).mp3")]
    public void Resolve_ReplacesThePlaceholders_IgnoringCase_AndAddsTheExtension(string pattern, string expected)
    {
        Assert.Equal(expected, ExportName.Resolve(pattern, "Song", "Artist", "Album", ".mp3"));
    }

    [Fact]
    public void Resolve_OtherBraces_StayAsWritten()
    {
        Assert.Equal("{year} - Song.lrc", ExportName.Resolve("{year} - {title}", "Song", "A", "B", ".lrc"));
    }

    [Fact]
    public void Resolve_EmptyValues_BecomeTheTexts()
    {
        Assert.Equal($"{PresentationTexts.ExportUnknownArtist}/{PresentationTexts.ExportUnknownAlbum}/{PresentationTexts.ExportUntitled}.mp3", ExportName.Resolve("{artist}/{album}/{title}", null, " ", "", ".mp3"));
    }

    [Fact]
    public void Resolve_ASlashInAValue_NeverMakesAFolder()
    {
        Assert.Equal("AC_DC - Back_In_Black.mp3", ExportName.Resolve("{artist} - {title}", "Back/In\\Black", "AC/DC", null, ".mp3"));
    }

    [Theory]
    [InlineData("{artist}/{title}", "Artist/Song.mp3")]
    [InlineData("{artist}\\{title}", "Artist/Song.mp3")]
    [InlineData("/{artist}//{title}/", "Artist/Song.mp3")]
    [InlineData("  {artist} / {title}  ", "Artist/Song.mp3")]
    public void Resolve_SlashesAndBackslashesMakeFolders_EmptyPartsAreDropped(string pattern, string expected)
    {
        Assert.Equal(expected, ExportName.Resolve(pattern, "Song", "Artist", "Album", ".mp3"));
    }

    [Theory]
    [InlineData("a:b", "a_b.mp3")]
    [InlineData("a*b?c\"d<e>f|g", "a_b_c_d_e_f_g.mp3")]
    [InlineData("tab\there", "tab_here.mp3")]
    public void Resolve_CharactersAFileNameCannotHold_BecomeUnderscores(string title, string expected)
    {
        Assert.Equal(expected, ExportName.Resolve("{title}", title, null, null, ".mp3"));
    }

    [Theory]
    [InlineData("../{title}", "_/Song.mp3")]
    [InlineData("{title}/../..", "Song/_/_.mp3")]
    [InlineData("./{title}", "_/Song.mp3")]
    [InlineData("C:/{title}", "C_/Song.mp3")]
    [InlineData("\\\\server\\share\\{title}", "server/share/Song.mp3")]
    [InlineData("/etc/{title}", "etc/Song.mp3")]
    public void Resolve_NeverLeavesTheFolderOfTheZip(string pattern, string expected)
    {
        string path = ExportName.Resolve(pattern, "Song", "Artist", "Album", ".mp3");

        Assert.Equal(expected, path);
        Assert.DoesNotContain("..", path.Split('/'));
        Assert.False(path.StartsWith('/'));
        Assert.DoesNotContain(':', path);
    }

    [Fact]
    public void Resolve_ATitleThatIsAPathItself_StaysInside()
    {
        string path = ExportName.Resolve("{title}", "../../etc/passwd", null, null, ".mp3");

        Assert.Equal(".._.._etc_passwd.mp3", path);
        Assert.DoesNotContain('/', path);
    }

    [Theory]
    [InlineData("Song.", "Song.mp3")]
    [InlineData("  Song  ", "Song.mp3")]
    [InlineData("Song. . ", "Song.mp3")]
    public void Resolve_TrailingDotsAndSpacesOfAPart_AreTrimmed(string title, string expected)
    {
        Assert.Equal(expected, ExportName.Resolve("{title}", title, null, null, ".mp3"));
    }

    [Fact]
    public void Resolve_EachPartIsCutTo120Characters_AndTheExtensionStays()
    {
        string path = ExportName.Resolve("{artist}/{title}", new string('t', 500), new string('a', 500), null, ".mp3");

        string[] partList = path.Split('/');
        Assert.Equal(new string('a', 120), partList[0]);
        Assert.Equal(120, partList[1].Length);
        Assert.EndsWith(".mp3", partList[1]);
        Assert.StartsWith(new string('t', 116), partList[1]);
    }

    [Theory]
    [InlineData("/", "Song.mp3")]
    [InlineData("  ", "Song.mp3")]
    [InlineData("///", "Song.mp3")]
    [InlineData("..", "_.mp3")]
    public void Resolve_APatternThatResolvesToNothing_FallsBackToTheTitle(string pattern, string expected)
    {
        Assert.Equal(expected, ExportName.Resolve(pattern, "Song", "Artist", "Album", ".mp3"));
    }

    [Fact]
    public void Resolve_AnExtensionWithoutADot_IsUsedAsGiven()
    {
        Assert.Equal("Song.lrc", ExportName.Resolve("{title}", "Song", null, null, ".lrc"));
        Assert.Equal("Song", ExportName.Resolve("{title}", "Song", null, null, ""));
    }
}
