using Noxy.NET.MusicTool.Services;
using Noxy.NET.Test.MusicTool.Fakes;

namespace Noxy.NET.Test.MusicTool;

public class SongTagWriterTest
{
    [Fact]
    public void Write_AllValues()
    {
        using TestFolder folder = new();
        string path = folder.CreateMp3("a.mp3");
        string cover = Path.Combine(folder.Path, "a.jpg");
        File.WriteAllBytes(cover, [0xFF, 0xD8, 0xFF, 0xD9]);

        SongTagWriter.Write(path, new("T", ["AC/DC", "B"], "Album", 1982, 3, ["Rock"]), cover);

        using TagLib.File file = TagLib.File.Create(path);
        Assert.Equal("T", file.Tag.Title);
        Assert.Equal(["AC/DC", "B"], file.Tag.Performers);
        Assert.Equal("Album", file.Tag.Album);
        Assert.Equal(1982u, file.Tag.Year);
        Assert.Equal(3u, file.Tag.Track);
        Assert.Equal(["Rock"], file.Tag.Genres);
        Assert.Single(file.Tag.Pictures);
    }
}
