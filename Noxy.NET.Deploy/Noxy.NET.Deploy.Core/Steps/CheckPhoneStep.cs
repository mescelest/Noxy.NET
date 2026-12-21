using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// Before the long build: is there one phone that can be installed to?
public class CheckPhoneStep : DeployStep
{
    public override string Name => "Check the phone";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string adb = context.Settings.AdbPath;
        if (!File.Exists(adb)) throw new DeployStepException($"adb was not found at {adb}. Set its path in Settings.");

        string output = await context.ReadLocal("Listing the devices", adb, ["devices"], token);
        AdbDevices devices = AdbDevices.Parse(output.Split('\n'));
        string? problem = devices.Problem;
        if (problem is not null) throw new DeployStepException(problem);

        context.Say($"Phone: {devices.Serial}");
    }
}
