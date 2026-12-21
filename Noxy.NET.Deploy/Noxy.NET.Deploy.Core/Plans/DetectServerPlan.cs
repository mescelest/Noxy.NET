using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

public static class DetectServerPlan
{
    public static DeployPlan Build(Action<ServerFacts> onDetected) => new("Detect the server", [new DetectServerStep(onDetected)], []);
}
