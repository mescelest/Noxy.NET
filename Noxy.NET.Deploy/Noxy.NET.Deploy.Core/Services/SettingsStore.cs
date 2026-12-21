using System.Text.Json;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Services;

// The settings file of the current user. Missing means the defaults.
public class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public DeploySettings Load()
    {
        if (!File.Exists(path)) return DeploySettings.Default;
        return JsonSerializer.Deserialize<DeploySettings>(File.ReadAllText(path), Options) ?? DeploySettings.Default;
    }

    public void Save(DeploySettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(settings, Options));
    }
}
