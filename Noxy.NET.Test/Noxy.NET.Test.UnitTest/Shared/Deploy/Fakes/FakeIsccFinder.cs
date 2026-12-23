using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Test.Shared.Deploy.Fakes;

public class FakeIsccFinder(Func<string?> path) : IIsccFinder
{
    public string? Locate(DeploySettings settings) => path();
}
