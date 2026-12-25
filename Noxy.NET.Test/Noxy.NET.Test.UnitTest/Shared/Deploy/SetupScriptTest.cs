using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class SetupScriptTest
{
    private static ServerSettings Server(string domain = "", string user = "pi") => new("10.0.0.2", user, "linux-arm64", 900, domain, "mediaplayer", 5000);

    private static string Build(ServerSettings server, params string[] parts) => SetupScript.Build(server, parts.ToHashSet(), "admin@example.com", "aabbcc", "112233");

    [Fact]
    public void Packages_WithoutDomain_InstallsFfmpegOnly()
    {
        string script = Build(Server(), SetupScript.PartPackages);

        Assert.Contains("sudo apt-get install -y ffmpeg", script);
        Assert.DoesNotContain("caddy", script);
    }

    [Fact]
    public void Packages_WithDomain_InstallsCaddyToo() => Assert.Contains("sudo apt-get install -y caddy", Build(Server("music.example"), SetupScript.PartPackages));

    [Fact]
    public void Swap_SetsAGigabyte() => Assert.Contains("CONF_SWAPSIZE=1024", Build(Server(), SetupScript.PartSwap));

    [Fact]
    public void Service_KeepsAnExistingSecretsFile()
    {
        string script = Build(Server(), SetupScript.PartService);

        Assert.Contains("if [ -f /etc/mediaplayer.env ]; then", script);
        Assert.Contains("kept as it is", script);
    }

    [Fact]
    public void Service_WritesTheValuesIntoTheFiles()
    {
        string script = Build(Server(), SetupScript.PartService);

        Assert.Contains("Accounts__Secret=aabbcc", script);
        Assert.DoesNotContain("Authentication__", script);
        Assert.DoesNotContain("Registration__", script);
        Assert.Contains("ConnectionStrings__Database=Data Source=/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite", script);
        Assert.Contains("User=pi", script);
        Assert.Contains("ExecStart=/opt/mediaplayer/Noxy.NET.MediaPlayer.API", script);
        Assert.Contains("sudo systemctl enable mediaplayer", script);
    }

    [Fact]
    public void Service_PointsAtTheLoginServer()
    {
        string script = SetupScript.Build(Server(), new HashSet<string> { SetupScript.PartService }, "", "aabbcc", "112233", "https://accounts.example");

        Assert.Contains("Accounts__Address=https://accounts.example/apps/mediaplayer\n", script);
        Assert.Contains("add the app mediaplayer", script);
        Assert.DoesNotContain("fill in Accounts__Address", script);
    }

    [Fact]
    public void Service_WithNoLoginServerKnown_SaysTheAddressIsToBeFilledIn()
    {
        string script = Build(Server(), SetupScript.PartService);

        Assert.Contains("Accounts__Address=\n", script);
        Assert.Contains("fill in Accounts__Address", script);
    }

    [Fact]
    public void Service_WithoutDomain_ListensOnEverythingAndHasNoProxy()
    {
        string script = Build(Server(), SetupScript.PartService);

        Assert.Contains("ASPNETCORE_URLS=http://0.0.0.0:5000", script);
        Assert.DoesNotContain("ForwardedHeaders", script);
    }

    [Fact]
    public void Service_WithDomain_ListensOnLocalhostBehindTheProxy()
    {
        string script = Build(Server("music.example"), SetupScript.PartService);

        Assert.Contains("ASPNETCORE_URLS=http://127.0.0.1:5000", script);
        Assert.Contains("ForwardedHeaders__KnownProxyList__0=127.0.0.1", script);
    }

    [Fact]
    public void Https_WritesTheCaddyfileForTheDomain()
    {
        string script = Build(Server("music.example"), SetupScript.PartHttps);

        Assert.Contains("import /etc/caddy/conf.d/*.caddy", script);
        Assert.Contains("/etc/caddy/conf.d/mediaplayer.caddy", script);
        Assert.Contains("music.example {", script);
        Assert.Contains("reverse_proxy 127.0.0.1:5000", script);
    }

    [Fact]
    public void Https_WithoutDomain_Throws() => Assert.Throws<DeployStepException>(() => Build(Server(), SetupScript.PartHttps));

    [Fact]
    public void Parts_AreInTheScriptsOrder()
    {
        string script = Build(Server("music.example"), SetupScript.PartHttps, SetupScript.PartService, SetupScript.PartSwap, SetupScript.PartPackages);

        int packages = script.IndexOf("== Packages", StringComparison.Ordinal);
        int swap = script.IndexOf("== Swap", StringComparison.Ordinal);
        int service = script.IndexOf("== Service", StringComparison.Ordinal);
        int https = script.IndexOf("== HTTPS", StringComparison.Ordinal);
        Assert.True(packages < swap && swap < service && service < https);
    }

    [Fact]
    public void Script_StartsWithSetE_HasNoCarriageReturns_AndNoPlaceholdersLeft()
    {
        string script = Build(Server("music.example"), SetupScript.PartPackages, SetupScript.PartSwap, SetupScript.PartService, SetupScript.PartHttps);

        Assert.StartsWith("set -e\n", script);
        Assert.DoesNotContain("\r", script);
        Assert.DoesNotContain("__", script.Replace("Accounts__", "").Replace("Authentication__", "").Replace("Registration__", "").Replace("ConnectionStrings__", "").Replace("Storage__", "").Replace("ForwardedHeaders__", "").Replace("List__", "").Replace("Proxy", ""));
    }

    [Theory]
    [InlineData("pi; rm -rf /")]
    [InlineData("a b")]
    public void BadUser_Throws(string user) => Assert.Throws<DeployStepException>(() => Build(Server(user: user), SetupScript.PartService));

    [Fact]
    public void BadDomain_Throws() => Assert.Throws<DeployStepException>(() => Build(Server("x.example; reboot"), SetupScript.PartHttps));

    private static ServerSettings MagpieServer(string domain = "") =>
        DeploySettings.Default.WithServer(DeployApp.Magpie, new("10.0.0.2", "pi", "linux-arm64", 900, domain, "magpie", 5001)).ServerFor(DeployApp.Magpie);

    private static string BuildFor(ServerSettings server, params string[] parts) => SetupScript.Build(server, parts.ToHashSet(), "me@example.com", "secret", "setupkey");

    [Fact]
    public void Magpie_Packages_HaveNoFfmpeg()
    {
        string script = BuildFor(MagpieServer(), SetupScript.PartPackages);

        Assert.Contains("== Packages", script);
        Assert.DoesNotContain("ffmpeg", script);
        Assert.DoesNotContain("apt-get install", script);
    }

    [Fact]
    public void Magpie_WithDomain_InstallsCaddy_AndNoFfmpeg()
    {
        string script = BuildFor(MagpieServer("filter.example"), SetupScript.PartPackages);

        Assert.Contains("sudo apt-get install -y caddy", script);
        Assert.DoesNotContain("ffmpeg", script);
    }

    [Fact]
    public void Magpie_Service_HasItsOwnNames_NoMediaFolder_AndNoStorage()
    {
        string script = BuildFor(MagpieServer(), SetupScript.PartService);

        Assert.Contains("sudo mkdir -p /opt/magpie /var/lib/magpie\n", script);
        Assert.DoesNotContain("/media", script);
        Assert.DoesNotContain("Storage__", script);
        Assert.Contains("if [ -f /etc/magpie.env ]; then", script);
        Assert.Contains("ConnectionStrings__Database=Data Source=/var/lib/magpie/Noxy.NET.PoE2ItemFilter.sqlite", script);
        Assert.Contains("ASPNETCORE_URLS=http://0.0.0.0:5001", script);
        Assert.Contains("Description=Noxy Magpie API", script);
        Assert.Contains("ExecStart=/opt/magpie/Noxy.NET.PoE2ItemFilter.API", script);
        Assert.Contains("sudo systemctl enable magpie", script);
        Assert.DoesNotContain("mediaplayer", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("__", script.Replace("Accounts__", "").Replace("Authentication__", "").Replace("Registration__", "").Replace("ConnectionStrings__", "").Replace("ForwardedHeaders__", "").Replace("List__", ""));
    }

    [Fact]
    public void MediaPlayer_Service_StillMakesTheMediaFolder()
    {
        string script = Build(Server(), SetupScript.PartService);

        Assert.Contains("sudo mkdir -p /opt/mediaplayer /var/lib/mediaplayer /var/lib/mediaplayer/media\n", script);
        Assert.Contains("Storage__RootPath=/var/lib/mediaplayer/media", script);
        Assert.Contains("Description=Noxy MediaPlayer API", script);
    }

    [Fact]
    public void Https_OfTheTwoApps_WriteTheirOwnCaddyFiles_AndNeitherNamesTheOther()
    {
        string media = BuildFor(Server("music.example"), SetupScript.PartHttps);
        string magpie = BuildFor(MagpieServer("filter.example"), SetupScript.PartHttps);

        Assert.Contains("/etc/caddy/conf.d/mediaplayer.caddy", media);
        Assert.Contains("/etc/caddy/conf.d/magpie.caddy", magpie);
        Assert.Contains("reverse_proxy 127.0.0.1:5001", magpie);
        Assert.Contains("filter.example {", magpie);
        Assert.DoesNotContain("music.example", magpie);
        Assert.DoesNotContain("filter.example", media);
    }

    [Fact]
    public void ThePathsOfTheTwoApps_NeverOverlap()
    {
        ServerSettings media = Server("music.example");
        ServerSettings magpie = MagpieServer("filter.example");

        Assert.Empty(new[] { media.AppDir, media.DataDir, media.EnvFile, media.RemoteDb }.Intersect([magpie.AppDir, magpie.DataDir, magpie.EnvFile, magpie.RemoteDb]));
        Assert.NotEqual(media.Service, magpie.Service);
        Assert.NotEqual(media.Port, magpie.Port);
    }
}
