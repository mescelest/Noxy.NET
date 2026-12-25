namespace Noxy.NET.Deploy.Models;

// Where the projects of one application are, below the repository folder of the settings.
public record RepoPaths(string RepoFolder, DeployApp App)
{
    private string AppFolder => Path.Combine(RepoFolder, App.Folder);

    public string Api => Path.Combine(AppFolder, App.ApiProject);
    public string Persistence => Path.Combine(AppFolder, App.PersistenceProject);
    public string WindowsAppProject => Path.Combine(AppFolder, PcName, PcName + ".csproj");
    public string AndroidAppProject => Path.Combine(AppFolder, App.AndroidAppProject ?? throw new InvalidOperationException($"{App.Name} has no phone app."), App.AndroidAppProject + ".csproj");
    private string PcName => App.WindowsAppProject ?? throw NoPcApp();
    private InvalidOperationException NoPcApp() => new($"{App.Name} has no PC app.");

    // The installer scripts belong to the deploy tool, not to the apps they pack.
    public string InstallerScript => Path.Combine(RepoFolder, "Noxy.NET.Deploy", "installers", App.InstallerName ?? throw NoPcApp());
}
