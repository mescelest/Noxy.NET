using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ExportNameSetTest
{
    [Fact]
    public void Add_ANewName_IsReturnedAsItIs()
    {
        ExportNameSet set = new();

        Assert.Equal("a.mp3", set.Add("a.mp3"));
        Assert.Equal("b.mp3", set.Add("b.mp3"));
    }

    [Fact]
    public void Add_TheSameNameAgain_IsNumberedBeforeTheExtension()
    {
        ExportNameSet set = new();

        Assert.Equal("a.mp3", set.Add("a.mp3"));
        Assert.Equal("a (2).mp3", set.Add("a.mp3"));
        Assert.Equal("a (3).mp3", set.Add("a.mp3"));
    }

    [Fact]
    public void Add_IgnoresCase_WhenItLooksForAClash()
    {
        ExportNameSet set = new();

        set.Add("a.mp3");

        Assert.Equal("A (2).MP3", set.Add("A.MP3"));
    }

    [Fact]
    public void Add_TheNumberingSkipsANameThatIsTaken()
    {
        ExportNameSet set = new();

        set.Add("a (2).mp3");
        set.Add("a.mp3");

        Assert.Equal("a (3).mp3", set.Add("a.mp3"));
    }

    [Fact]
    public void Add_FoldersCount_SameNameInTwoFoldersIsNoClash_ButDifferingInCaseIs()
    {
        ExportNameSet set = new();

        Assert.Equal("x/a.mp3", set.Add("x/a.mp3"));
        Assert.Equal("y/a.mp3", set.Add("y/a.mp3"));
        Assert.Equal("x/A (2).mp3", set.Add("x/A.mp3"));
    }

    [Fact]
    public void Add_ANameWithoutAnExtension_IsNumberedAtTheEnd()
    {
        ExportNameSet set = new();

        set.Add("folder/name");

        Assert.Equal("folder/name (2)", set.Add("folder/name"));
    }

    [Fact]
    public void Add_ADotInAFolderName_IsNotTakenForAnExtension()
    {
        ExportNameSet set = new();

        set.Add("v1.2/name");

        Assert.Equal("v1.2/name (2)", set.Add("v1.2/name"));
    }
}
