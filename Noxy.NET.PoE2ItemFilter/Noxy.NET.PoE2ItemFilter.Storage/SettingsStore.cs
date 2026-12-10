using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

public class SettingsStore(string pathFile, string folderGameDefault) : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public AppSettings Read()
    {
        try
        {
            if (File.Exists(pathFile) && Deserialize(File.ReadAllText(pathFile)) is { } settings) return settings;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Unreadable is the same as missing: the app starts with the defaults.
        }

        return new() { FolderGame = folderGameDefault };
    }

    public async Task Write(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(pathFile)!);
        await File.WriteAllTextAsync(pathFile, Serialize(settings));
    }

    public string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    public AppSettings? Deserialize(string json)
    {
        try
        {
            AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, Options);

            return string.IsNullOrWhiteSpace(settings?.FolderGame) ? null : settings;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public bool FolderExists(string folder) => Directory.Exists(folder);
}
