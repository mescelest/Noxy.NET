using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Presentation.Declarations;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class HotkeyCatalogTest
{
    [Fact]
    public void FindClash_Space_ReturnsSpaceHotkey()
    {
        Assert.Same(HotkeyCatalog.Space, HotkeyCatalog.FindClash(KeyCombo.Parse("Space")!));
    }

    [Fact]
    public void FindClash_MediaKey_ReturnsThatHotkey()
    {
        Assert.Same(HotkeyCatalog.MediaNext, HotkeyCatalog.FindClash(KeyCombo.Parse("MediaTrackNext")!));
    }

    [Fact]
    public void FindClash_CtrlKeyK_IsNull()
    {
        Assert.Null(HotkeyCatalog.FindClash(KeyCombo.Parse("Ctrl+KeyK")!));
    }

    [Fact]
    public void HotkeyCatalog_HasNoDuplicateKeys()
    {
        List<string> keyList = [.. HotkeyCatalog.HotkeyList.Select(x => x.Key)];

        Assert.Equal(keyList.Count, keyList.Distinct().Count());
    }

    [Fact]
    public void SearchDefault_IsTheSettingDefault_AndAValidCombo()
    {
        Assert.Equal(SettingCatalog.SearchHotkeyDefault, HotkeyCatalog.SearchDefault);
        Assert.True(KeyCombo.Parse(HotkeyCatalog.SearchDefault)!.HasModifier);
    }
}
