using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Interfaces;

// A thing the tool deploys to: a server, an app. It has a name, actions, and a status that is read when asked.
public interface IDeployTarget
{
    string Name { get; }

    IReadOnlyList<DeployAction> Actions { get; }

    Task<TargetStatus> ReadStatus(DeployContext context, CancellationToken token);
}
