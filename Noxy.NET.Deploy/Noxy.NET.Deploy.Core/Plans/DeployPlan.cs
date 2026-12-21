using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

// What one action does: the steps in order, then the steps that always run after them.
public record DeployPlan(string Name, IReadOnlyList<DeployStep> Steps, IReadOnlyList<DeployStep> Finally)
{
    public RunKindEnum Kind { get; init; } = RunKindEnum.Deploy;
}
