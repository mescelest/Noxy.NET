using System.ComponentModel;

namespace Noxy.NET.Deploy.Models;

// The folders of one application on this PC: where its PC app is installed, and where a build leaves its installer and its APK.
public record AppFolders(string InstallFolder, string InstallerFolder, string ApkFolder)
{
    // The install folder is where an installer that asks for no administrator puts a program by default.
    public static AppFolders DefaultFor(DeployApp app)
    {
        string output = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Noxy Deploy", app.Name);
        return new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", app.Name), output, output);
    }

    public string Of(FolderKindEnum kind) => kind switch
    {
        FolderKindEnum.Install => InstallFolder,
        FolderKindEnum.Installer => InstallerFolder,
        FolderKindEnum.Apk => ApkFolder,
        _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(FolderKindEnum))
    };

    public AppFolders With(FolderKindEnum kind, string folder) => kind switch
    {
        FolderKindEnum.Install => this with { InstallFolder = folder },
        FolderKindEnum.Installer => this with { InstallerFolder = folder },
        FolderKindEnum.Apk => this with { ApkFolder = folder },
        _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(FolderKindEnum))
    };
}
