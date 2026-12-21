namespace Noxy.NET.Deploy.Steps;

public class RestartServiceStep : DeployStep
{
    public override string Name => "Restart the service";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string service = context.Server.Service;
        context.Say("Restarting the service...");
        await context.RunRemote($"sudo systemctl restart {service} && systemctl is-active {service}", token);
    }
}
