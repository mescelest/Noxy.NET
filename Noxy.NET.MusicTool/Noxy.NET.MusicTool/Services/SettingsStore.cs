using System.Text.Json;

namespace Noxy.NET.MusicTool.Services;

public class SettingsStore(string pathFile)
{
    private const string KeyFolderSave = "FolderSave";

    public string ReadFolderSave()
    {
        try
        {
            if (File.Exists(pathFile) && JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(pathFile))?.GetValueOrDefault(KeyFolderSave) is { Length: > 0 } folder) return folder;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // Unreadable is the same as missing: the app starts with the default.
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
    }

    public void WriteFolderSave(string folder)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(pathFile)!);
        File.WriteAllText(pathFile, JsonSerializer.Serialize(new Dictionary<string, string> { [KeyFolderSave] = folder }));
    }
}
