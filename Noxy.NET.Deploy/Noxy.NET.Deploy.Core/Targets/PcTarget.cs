using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Targets;

// The Windows app of one application, built here and packed into an installer.
public class PcTarget(DeployApp app, Func<DeploySettings, string?> findIscc) : IDeployTarget
{
    public const string ActionInstall = "Build and install";
    public const string ActionBuildOnly = "Build the installer only";

    public const string StatusReady = "Ready to build";
    public const string StatusNoIscc = "Inno Setup was not found";
    public const string StatusNoSdk = ".NET SDK was not found";

    public PcTarget(DeployApp app) : this(app, IsccFinder.Locate) { }

    public string Name => "PC app";

    public IReadOnlyList<DeployAction> Actions { get; } =
    [
        new(ActionInstall, "install_desktop", [], false, input => ServerTarget.Named(app, PcInstallerPlan.Build(true, input.Folder ?? "", findIscc)))
        {
            Description = "Builds the app and the installer, installs it into the folder below without opening the installer, and starts the app.",
            Folder = FolderKindEnum.Install
        },
        new(ActionBuildOnly, "inventory_2", [], false, input => ServerTarget.Named(app, PcInstallerPlan.Build(false, input.Folder ?? "", findIscc)))
        {
            Description = "Builds the app and the installer and stops there. The installer is put in the folder below.",
            Folder = FolderKindEnum.Installer
        }
    ];

    public async Task<TargetStatus> ReadStatus(DeployContext context, CancellationToken token)
    {
        string? iscc = findIscc(context.Settings);
        if (iscc is null) return new(StatusNoIscc, false);

        int code = await context.Local.Run("dotnet", ["--version"], null, _ => { }, token);
        return code == 0 ? new(StatusReady, true, iscc) : new(StatusNoSdk, false);
    }
}
