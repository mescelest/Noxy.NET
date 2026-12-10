using Noxy.NET.MusicTool.Services;
using Noxy.NET.Test.MusicTool.Fakes;

namespace Noxy.NET.Test.MusicTool;

public class SettingsStoreTest
{
    private static string FolderMusic => Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);

    [Fact]
    public void WriteThenRead()
    {
        using TestFolder folder = new();
        SettingsStore store = new(Path.Combine(folder.Path, "sub", "settings.json"));
        Assert.Equal(FolderMusic, store.ReadFolderSave());
        store.WriteFolderSave(@"D:\Songs");
        Assert.Equal(@"D:\Songs", store.ReadFolderSave());
    }

    [Fact]
    public void Read_BrokenFile()
    {
        using TestFolder folder = new();
        string path = Path.Combine(folder.Path, "settings.json");
        File.WriteAllText(path, "{");
        Assert.Equal(FolderMusic, new SettingsStore(path).ReadFolderSave());
    }
}
