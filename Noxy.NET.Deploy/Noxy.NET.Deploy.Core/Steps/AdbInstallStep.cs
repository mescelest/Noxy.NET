using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// Installs the APK over the app on the phone, keeping its data.
public class AdbInstallStep : DeployStep
{
    public override string Name => "Install on the phone";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        List<string> lineList = [];
        int code = await context.Local.Run(context.Settings.AdbPath, ["install", "-r", PhoneBuild.Apk(context)], null, line =>
        {
            context.Log(line);
            lineList.Add(line.Text);
        }, token);

        if (lineList.Any(line => line.Contains("INSTALL_FAILED_UPDATE_INCOMPATIBLE", StringComparison.Ordinal)))
        {
            throw new DeployStepException("The app on the phone is signed with another key. Uninstall it on the phone, which removes its downloads and sign-in, then run this again.");
        }

        if (code != 0) throw new DeployStepException("The install failed. The message above is from adb.");
        if (!lineList.Any(line => line.Contains("Success", StringComparison.Ordinal))) throw new DeployStepException("adb did not report Success. The message above is from adb.");

        context.Say("Installed.");
    }
}
