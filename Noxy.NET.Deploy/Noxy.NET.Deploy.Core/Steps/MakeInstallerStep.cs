using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// Packs the published app into the one-file installer with the Inno Setup compiler.
public class MakeInstallerStep(PcBuild build) : DeployStep
{
    public override string Name => "Make the installer";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        await context.RunLocal("Making the installer", build.Compiler,
            [$"/DSourceFolder={PcBuild.PublishFolder(context)}", $"/DAppVersion={build.Version}", $"/DOutputFolder={PcBuild.OutputFolder(context)}", context.Paths.InstallerScript], null, token);

        string setup = PcBuild.SetupFile(context);
        if (!File.Exists(setup)) throw new DeployStepException($"The installer was not made at {setup} ({context.App.SetupName}).");

        context.Say($"Built {setup}");
    }
}
