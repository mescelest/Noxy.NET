using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// Runs the installer in the background, into the folder the user chose, and opens the program once it is installed.
public class InstallPcAppStep(string folder) : DeployStep
{
    public override string Name => "Install the PC app";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(folder)) throw new DeployStepException("Choose the folder to install into.");

        context.Say($"Installing into {folder}...");
        await context.RunLocal("The installer", PcBuild.SetupFile(context), ["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/CLOSEAPPLICATIONS", $"/DIR={folder}"], null, token);

        string exe = Path.Combine(folder, context.App.ExeName!);
        if (!File.Exists(exe)) throw new DeployStepException($"The installer finished, but {exe} is not there.");

        context.Local.Start(exe);
        context.Say($"Installed, and {context.App.Name} is starting.");
    }
}
