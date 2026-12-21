namespace Noxy.NET.Deploy.Steps;

// Starts the service again, when it exists. The last step of every run that stopped it.
public class StartServiceStep : DeployStep
{
    public override string Name => "Start the service";
    public override bool MayLeaveServiceStopped => true;

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string service = context.Server.Service;
        if (!await context.TestRemote($"systemctl cat {service} >/dev/null 2>&1", token)) return;

        context.Say("Starting the service...");
        await context.RunRemote($"sudo systemctl restart {service} && systemctl is-active {service}", token);
    }
}
