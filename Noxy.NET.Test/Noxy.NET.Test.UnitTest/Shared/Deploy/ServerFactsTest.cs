using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Test.Shared.Deploy;

public class ServerFactsTest
{
    private static string[] Lines(string arch, string apt, string systemd, string memory) =>
        [$"ARCH={arch}", $"APT={apt}", $"SYSTEMD={systemd}", $"MemTotal:        {memory} kB"];

    [Fact]
    public void Parse_Pi()
    {
        ServerFacts facts = ServerFacts.Parse(Lines("aarch64", "/usr/bin/apt-get", "/usr/bin/systemctl", "948000"));

        Assert.Equal("linux-arm64", facts.Runtime);
        Assert.Equal(926, facts.MemoryMb);
        Assert.True(facts.LowMemory);
    }

    [Fact]
    public void Parse_X64_PlentyOfMemory()
    {
        ServerFacts facts = ServerFacts.Parse(Lines("x86_64", "/usr/bin/apt-get", "/usr/bin/systemctl", "8000000"));

        Assert.Equal("linux-x64", facts.Runtime);
        Assert.False(facts.LowMemory);
    }

    [Fact]
    public void Parse_Armv7() => Assert.Equal("linux-arm", ServerFacts.Parse(Lines("armv7l", "/a", "/s", "1000000")).Runtime);

    [Fact]
    public void Parse_NoApt_Throws() => Assert.Contains("apt-get", Assert.Throws<UnsupportedServerException>(() => ServerFacts.Parse(Lines("x86_64", "", "/s", "1000000"))).Message);

    [Fact]
    public void Parse_NoSystemd_Throws() => Assert.Contains("systemd", Assert.Throws<UnsupportedServerException>(() => ServerFacts.Parse(Lines("x86_64", "/a", "", "1000000"))).Message);

    [Fact]
    public void Parse_UnknownArch_Throws() => Assert.Contains("riscv64", Assert.Throws<UnsupportedServerException>(() => ServerFacts.Parse(Lines("riscv64", "/a", "/s", "1000000"))).Message);
}
