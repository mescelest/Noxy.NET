using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Targets;

// The MediaPlayer app for the Android phone, signed with the user's own key and installed over USB.
public class PhoneTarget(string keyFolder) : IDeployTarget
{
    public const string ActionInstall = "Build and install";
    public const string ActionBuildOnly = "Build the APK only";

    public const string StatusConnected = "Phone connected";
    public const string StatusNoPhone = "No phone connected";
    public const string StatusNoAdb = "adb was not found";

    public string Name => "Phone app";

    public IReadOnlyList<DeployAction> Actions { get; } =
    [
        new(ActionInstall, "install_mobile", [], false, _ => ServerTarget.Named(DeployApp.MediaPlayer, PhoneInstallPlan.Build(true, keyFolder: keyFolder)))
        {
            Description = "Builds the app, signs it with your own key and installs it on the phone over USB.",
            AsksSigningKey = true
        },
        new(ActionBuildOnly, "inventory_2", [], false, input => ServerTarget.Named(DeployApp.MediaPlayer, PhoneInstallPlan.Build(false, input.Folder ?? "", keyFolder)))
        {
            Description = "Builds and signs the APK and stops there, without installing it. The APK is put in the folder below.",
            Folder = FolderKindEnum.Apk
        }
    ];

    public async Task<TargetStatus> ReadStatus(DeployContext context, CancellationToken token)
    {
        string adb = context.Settings.AdbPath;
        if (!File.Exists(adb)) return new(StatusNoAdb, false, adb);

        string output = await context.ReadLocal("Listing the devices", adb, ["devices"], token);
        AdbDevices devices = AdbDevices.Parse(output.Split('\n'));
        return devices.Problem is null ? new(StatusConnected, true, devices.Serial) : new(StatusNoPhone, false, devices.Problem);
    }
}
