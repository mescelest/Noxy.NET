using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;

namespace Noxy.NET.Deploy.Steps;

// Looks for Inno Setup first, so a missing one is found before the long publish and not after it.
public class FindInstallerToolStep(PcBuild build, IIsccFinder finder) : DeployStep
{
    public override string Name => "Find Inno Setup";

    public override Task Run(DeployContext context, CancellationToken token)
    {
        build.Compiler = finder.Locate(context.Settings)
                         ?? throw new DeployStepException("Inno Setup was not found. Install it with: winget install JRSoftware.InnoSetup (or set the path of ISCC.exe in Settings).");
        context.Say($"Using {build.Compiler}");
        return Task.CompletedTask;
    }
}
