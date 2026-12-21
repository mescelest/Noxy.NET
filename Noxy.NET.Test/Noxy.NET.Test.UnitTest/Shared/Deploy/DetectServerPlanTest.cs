using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class DetectServerPlanTest
{
    private readonly FakeRemoteSession _remote = new();

    private Task<RunReport> Run(Action<ServerFacts> onDetected)
    {
        DeployContext context = new(_remote, new FakeLocalProcess(), DeploySettings.Default, Path.GetTempPath(), _ => { });
        return new DeployRun(new()).Run(DetectServerPlan.Build(onDetected), context, _ => { }, CancellationToken.None);
    }

    [Fact]
    public async Task Run_HandsTheFactsToTheCaller()
    {
        _remote.OutputByPrefix[ServerProbe.FactsCommand] = ["ARCH=armv7l", "APT=/a", "SYSTEMD=/s", "MemTotal: 1024000 kB"];
        ServerFacts? seen = null;

        RunReport report = await Run(facts => seen = facts);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.Equal("linux-arm", seen?.Runtime);
    }

    [Fact]
    public async Task Run_UnsupportedServer_FailsWithTheReason_AndHandsOverNothing()
    {
        _remote.OutputByPrefix[ServerProbe.FactsCommand] = ["ARCH=x86_64", "APT=", "SYSTEMD=/s", "MemTotal: 1024000 kB"];
        bool called = false;

        RunReport report = await Run(_ => called = true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("apt-get", report.Message);
        Assert.False(called);
    }
}
