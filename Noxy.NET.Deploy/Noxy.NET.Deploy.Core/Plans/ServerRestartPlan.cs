using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

public static class ServerRestartPlan
{
    public static DeployPlan Build() => new("Restart the service", [new RestartServiceStep()], []);
}
