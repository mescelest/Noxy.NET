using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

public class MakeExecutableStep : DeployStep
{
    public override string Name => "Make the app executable";

    public override Task Run(DeployContext context, CancellationToken token) =>
        context.RunRemote($"chmod +x {ShellQuote.Of(context.Server.AppDir + "/" + context.App.ApiBinary)}", token);
}
