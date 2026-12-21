using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Test.Shared.Deploy;

public class ServerSettingsTest
{
    private static ServerSettings Of(string service) => new("192.168.1.2", "pi", "linux-arm64", 900, "", service, 5000);

    [Fact]
    public void Paths_FollowFromServiceName()
    {
        ServerSettings settings = Of("play");

        Assert.Equal("pi@192.168.1.2", settings.Target);
        Assert.Equal("/opt/play", settings.AppDir);
        Assert.Equal("/var/lib/play", settings.DataDir);
        Assert.Equal("/etc/play.env", settings.EnvFile);
        Assert.Equal("/var/lib/play/Noxy.NET.MediaPlayer.sqlite", settings.RemoteDb);
    }

    [Fact]
    public void Service_WithSemicolon_Throws() => Assert.Throws<ArgumentException>(() => Of("a;b"));

    [Fact]
    public void HasDomain_FalseWhenEmpty() => Assert.False(Of("play").HasDomain);

    [Fact]
    public void Default_UsesMediaplayerAndPort5000()
    {
        Assert.Equal("mediaplayer", ServerSettings.Default.Service);
        Assert.Equal(5000, ServerSettings.Default.Port);
    }
}
