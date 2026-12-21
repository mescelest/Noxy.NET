namespace Noxy.NET.Deploy.Steps;

// Stops the service, when it exists yet.
public class StopServiceStep : DeployStep
{
    public override string Name => "Stop the service";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string service = context.Server.Service;
        if (!await context.TestRemote($"systemctl cat {service} >/dev/null 2>&1", token))
        {
            context.Say($"The service '{service}' does not exist on the server yet, nothing to stop.");
            return;
        }

        context.Say("Stopping the service...");
        await context.RunRemote($"sudo systemctl stop {service}", token);
    }
}
