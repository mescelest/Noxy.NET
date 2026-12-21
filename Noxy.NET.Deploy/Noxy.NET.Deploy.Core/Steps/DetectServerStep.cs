using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// Asks the server what it is and hands the answer to whoever wants it (the settings form).
public class DetectServerStep(Action<ServerFacts> onDetected) : DeployStep
{
    public override string Name => "Detect the server";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        context.Say($"Checking {context.Server.Target}...");
        ServerFacts facts = await ServerProbe.Detect(context.Remote, token);
        context.Say($"Detected {facts.Runtime}, {facts.MemoryMb} MB RAM.");
        onDetected(facts);
    }
}
