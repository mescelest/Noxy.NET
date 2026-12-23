using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Services;

// Finds the Inno Setup compiler: the setting, then the PATH, then the places Inno Setup 6 installs to.
public class IsccFinder : IIsccFinder
{
    private const string FileName = "ISCC.exe";

    public static string? Find(DeploySettings settings, Func<string, bool> exists, string? onPath)
    {
        if (settings.IsccPath.Length > 0 && exists(settings.IsccPath)) return settings.IsccPath;
        if (onPath is not null) return onPath;

        foreach (string? root in new[] { Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("LOCALAPPDATA") is { } local ? Path.Combine(local, "Programs") : null })
        {
            if (string.IsNullOrEmpty(root)) continue;

            string candidate = Path.Combine(root, "Inno Setup 6", FileName);
            if (exists(candidate)) return candidate;
        }

        return null;
    }

    // The first folder of the PATH variable that holds the compiler.
    public static string? OnPath(string? pathVariable, Func<string, bool> exists)
    {
        if (string.IsNullOrEmpty(pathVariable)) return null;

        foreach (string folder in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string candidate = Path.Combine(folder, FileName);
            if (exists(candidate)) return candidate;
        }

        return null;
    }

    // On this PC.
    public string? Locate(DeploySettings settings) => Find(settings, File.Exists, OnPath(Environment.GetEnvironmentVariable("PATH"), File.Exists));
}
