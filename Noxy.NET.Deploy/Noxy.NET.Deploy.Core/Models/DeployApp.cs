namespace Noxy.NET.Deploy.Models;

// An application the tool deploys: where its projects are and the names that differ between the apps (service, database, installer).
public record DeployApp(
    string Key,
    string Name,
    string Folder,
    string ApiProject,
    string PersistenceProject,
    string? WindowsAppProject,
    string? AndroidAppProject,
    string DefaultService,
    int DefaultPort,
    string DatabaseFile,
    IReadOnlyList<string> PackageList,
    bool HasMedia,
    string? InstallerName,
    string? SetupName,
    string? ExeName)
{
    public static readonly DeployApp MediaPlayer = new("mediaplayer", "MediaPlayer", "Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.API", "Noxy.NET.MediaPlayer.Persistence",
        "Noxy.NET.MediaPlayer.WindowsApp", "Noxy.NET.MediaPlayer.AndroidApp", "mediaplayer", 5000, "Noxy.NET.MediaPlayer.sqlite", ["ffmpeg"], true,
        "NoxyPlayer.iss", "NoxyPlayer-Setup.exe", "NoxyPlayer.exe");

    public static readonly DeployApp Magpie = new("magpie", "Magpie", "Noxy.NET.PoE2ItemFilter", "Noxy.NET.PoE2ItemFilter.API", "Noxy.NET.PoE2ItemFilter.ServerPersistence",
        "Noxy.NET.PoE2ItemFilter.WindowsApp", null, "magpie", 5001, "Noxy.NET.PoE2ItemFilter.sqlite", [], false,
        "Magpie.iss", "Magpie-Setup.exe", "Magpie.exe");

    public static readonly DeployApp IdleGame = new("idlegame", "Idle game", "Noxy.NET.IdleGame", "Noxy.NET.IdleGame.API", "Noxy.NET.IdleGame.ServerPersistence",
        "Noxy.NET.IdleGame.WindowsApp", null, "idlegame", 5002, "Noxy.NET.IdleGame.sqlite", [], false,
        "IdleGame.iss", "IdleGame-Setup.exe", "IdleGame.exe");

    // The login server: a server only. Its admin app is run from the repository, and its apps and mail are added to the env file by hand. The other servers point at it.
    public static readonly DeployApp Accounts = new("accounts", "Noxy Accounts", "Noxy.NET.Accounts", "Noxy.NET.Accounts.API", "Noxy.NET.Accounts.ServerPersistence",
        null, null, "accounts", 5003, "Noxy.NET.Accounts.sqlite", [], false,
        null, null, null);

    public static IReadOnlyList<DeployApp> All { get; } = [MediaPlayer, Magpie, IdleGame, Accounts];

    // The binary the service runs: the API project publishes under its own name.
    public string ApiBinary => ApiProject;

    public bool HasPc => WindowsAppProject is not null;

    public bool HasPhone => AndroidAppProject is not null;

    public static DeployApp? Find(string key) => All.FirstOrDefault(app => app.Key == key);
}
