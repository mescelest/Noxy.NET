using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class ServerProbeTest
{
    private const string FactsCommand = "echo ARCH=$(uname -m)";

    private readonly FakeRemoteSession _remote = new();

    [Fact]
    public async Task Detect_SendsTheFactsCommand_AndParsesTheAnswer()
    {
        _remote.OutputByPrefix[FactsCommand] = ["ARCH=aarch64", "APT=/usr/bin/apt-get", "SYSTEMD=/usr/bin/systemctl", "MemTotal:        948000 kB"];

        ServerFacts facts = await ServerProbe.Detect(_remote, CancellationToken.None);

        Assert.Contains(_remote.Calls, call => call.StartsWith("run: " + FactsCommand, StringComparison.Ordinal));
        Assert.Equal("linux-arm64", facts.Runtime);
        Assert.Equal(926, facts.MemoryMb);
    }

    [Fact]
    public async Task Detect_NoApt_Throws()
    {
        _remote.OutputByPrefix[FactsCommand] = ["ARCH=x86_64", "APT=", "SYSTEMD=/usr/bin/systemctl", "MemTotal:        948000 kB"];

        await Assert.ThrowsAsync<UnsupportedServerException>(() => ServerProbe.Detect(_remote, CancellationToken.None));
    }

    [Fact]
    public async Task Detect_CommandFails_ThrowsWithTheServerNamed()
    {
        _remote.ExitCodeByPrefix[FactsCommand] = 255;

        DeployStepException e = await Assert.ThrowsAsync<DeployStepException>(() => ServerProbe.Detect(_remote, CancellationToken.None));

        Assert.Contains("255", e.Message);
    }
}
