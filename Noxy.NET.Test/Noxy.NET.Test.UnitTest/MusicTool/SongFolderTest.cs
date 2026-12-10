using Noxy.NET.MusicTool.Services;
using Noxy.NET.Test.MusicTool.Fakes;

namespace Noxy.NET.Test.MusicTool;

public class SongFolderTest
{
    [Fact]
    public void Move_NameTaken()
    {
        using TestFolder source = new();
        using TestFolder target = new();
        File.WriteAllText(Path.Combine(target.Path, "S.mp3"), "old");

        string second = SongFolder.Move(source.CreateMp3("1.mp3"), target.Path, "S.mp3");
        string third = SongFolder.Move(source.CreateMp3("2.mp3"), target.Path, "S.mp3");

        Assert.Equal("S (2).mp3", Path.GetFileName(second));
        Assert.Equal("S (3).mp3", Path.GetFileName(third));
        Assert.Equal("old", File.ReadAllText(Path.Combine(target.Path, "S.mp3")));
    }
}
