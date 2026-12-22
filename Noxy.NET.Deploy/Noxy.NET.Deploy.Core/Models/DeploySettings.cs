using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Models;

// Everything the tool remembers between sessions. Never a password.
// What is global (the tools) is here; every application has its own server and its own folders.
public record DeploySettings(string RepoFolder, string AdbPath, string SdkPath, string IsccPath)
{
    // The folder of the key the phone app is signed with.
    public string SigningKeyFolder { get; init; } = PhoneBuild.DefaultKeyFolder;

    // The server of each application, by the application's key. An application without one has the defaults.
    public IReadOnlyDictionary<string, ServerSettings> ServerMap { get; init; } = new Dictionary<string, ServerSettings>();

    // The folders of each application, by the application's key.
    public IReadOnlyDictionary<string, AppFolders> FolderMap { get; init; } = new Dictionary<string, AppFolders>();

    public static DeploySettings Default => new("", @"C:\Android\sdk\platform-tools\adb.exe", @"C:\Android\sdk", "");

    // The application's server: its own machine, with the application's own service, domain and port.
    public ServerSettings ServerFor(DeployApp app) => (ServerMap.GetValueOrDefault(app.Key) ?? ServerSettings.DefaultFor(app)) with { App = app };

    public DeploySettings WithServer(DeployApp app, ServerSettings server) => this with { ServerMap = new Dictionary<string, ServerSettings>(ServerMap) { [app.Key] = server } };

    public AppFolders FoldersFor(DeployApp app) => FolderMap.GetValueOrDefault(app.Key) ?? AppFolders.DefaultFor(app);

    public DeploySettings WithFolders(DeployApp app, AppFolders folders) => this with { FolderMap = new Dictionary<string, AppFolders>(FolderMap) { [app.Key] = folders } };
}
