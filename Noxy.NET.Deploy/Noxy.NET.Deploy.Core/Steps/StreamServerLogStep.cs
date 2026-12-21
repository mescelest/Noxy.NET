using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// The live log of the service (journalctl -f) until the user stops it. Stopping is how it ends well.
public class StreamServerLogStep : DeployStep
{
    public override string Name => "Show the live log";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        context.Say("Live log. Cancel to stop.");
        try
        {
            int code = await context.Remote.Run($"journalctl -u {context.Server.Service} -f", context.Log, token);
            if (code != 0) throw new DeployStepException($"journalctl ended with exit code {code}.");
        }
        catch (OperationCanceledException)
        {
            context.Say("Stopped.");
        }
    }
}
