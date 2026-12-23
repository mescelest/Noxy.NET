using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;

namespace Noxy.NET.Deploy.Services;

// Looks for keytool and apksigner on this PC.
public class PhoneToolFinder : IPhoneToolFinder
{
    public string FindKeytool()
    {
        string? onPath = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(folder => Path.Combine(folder, "keytool.exe")).FirstOrDefault(File.Exists);
        if (onPath is not null) return onPath;

        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        List<string> candidateList = [];
        if (Environment.GetEnvironmentVariable("JAVA_HOME") is { Length: > 0 } javaHome) candidateList.Add(Path.Combine(javaHome, "bin", "keytool.exe"));
        candidateList.AddRange(Matching(Path.Combine(programFiles, "Microsoft"), "jdk-*"));
        candidateList.AddRange(Matching(Path.Combine(programFiles, "Android", "openjdk"), "*"));

        return candidateList.Where(File.Exists).Select(Path.GetFullPath).LastOrDefault()
               ?? throw new DeployStepException("keytool was not found. Install a JDK.");
    }

    private static IEnumerable<string> Matching(string folder, string pattern) =>
        Directory.Exists(folder) ? Directory.GetDirectories(folder, pattern).Select(directory => Path.Combine(directory, "bin", "keytool.exe")) : [];

    public string FindApksigner(string sdkFolder)
    {
        string buildTools = Path.Combine(sdkFolder, "build-tools");
        string? found = Directory.Exists(buildTools)
            ? Directory.GetDirectories(buildTools)
                .Select(directory => (Directory: directory, Version: Version.TryParse(Path.GetFileName(directory), out Version? version) ? version : null))
                .Where(entry => entry.Version is not null && File.Exists(Path.Combine(entry.Directory, "apksigner.bat")))
                .OrderBy(entry => entry.Version)
                .Select(entry => Path.Combine(entry.Directory, "apksigner.bat"))
                .LastOrDefault()
            : null;

        return found ?? throw new DeployStepException($"apksigner was not found under {sdkFolder}. Set the Android SDK folder in Settings.");
    }
}
