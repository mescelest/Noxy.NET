using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

public static class SshKeyPlan
{
    public static DeployPlan Build() => new("Set up SSH key login", [new CreateSshKeyStep(), new InstallSshKeyStep()], []);
}
