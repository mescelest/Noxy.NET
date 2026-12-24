using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

// The third application: its names, paths and setup script.
public class IdleGameDeployTest
{
    private static ServerSettings Server(string domain = "") =>
        DeploySettings.Default.WithServer(DeployApp.IdleGame, new("10.0.0.2", "pi", "linux-arm64", 900, domain, "idlegame", 5002)).ServerFor(DeployApp.IdleGame);

    [Fact]
    public void App_HasItsNamesAndPaths()
    {
        RepoPaths paths = new(@"D:\repo", DeployApp.IdleGame);

        Assert.Equal(DeployApp.IdleGame, DeployApp.Find("idlegame"));
        Assert.Equal(Path.Combine(@"D:\repo", "Noxy.NET.IdleGame", "Noxy.NET.IdleGame.API"), paths.Api);
        Assert.Equal(Path.Combine(@"D:\repo", "Noxy.NET.IdleGame", "Noxy.NET.IdleGame.ServerPersistence"), paths.Persistence);
        Assert.Equal(Path.Combine(@"D:\repo", "Noxy.NET.IdleGame", "Noxy.NET.IdleGame.WindowsApp", "Noxy.NET.IdleGame.WindowsApp.csproj"), paths.WindowsAppProject);
        Assert.Equal(Path.Combine(@"D:\repo", "Noxy.NET.Deploy", "installers", "IdleGame.iss"), paths.InstallerScript);
        Assert.Equal("IdleGame-Setup.exe", DeployApp.IdleGame.SetupName);
        Assert.Equal("IdleGame.exe", DeployApp.IdleGame.ExeName);
        Assert.False(DeployApp.IdleGame.HasPhone);
    }

    [Fact]
    public void Apps_ShareNoDefaultPortOrService()
    {
        Assert.Equal(DeployApp.All.Count, DeployApp.All.Select(app => app.DefaultPort).Distinct().Count());
        Assert.Equal(DeployApp.All.Count, DeployApp.All.Select(app => app.DefaultService).Distinct().Count());
        Assert.Equal(5002, DeploySettings.Default.ServerFor(DeployApp.IdleGame).Port);
    }

    [Fact]
    public void SetupScript_UsesTheGamesNames_AndNoFfmpegOrMedia()
    {
        string script = SetupScript.Build(Server("game.example"), new HashSet<string> { SetupScript.PartPackages, SetupScript.PartService }, "me@example.com", "secret", "setupkey");

        Assert.Contains("ConnectionStrings__Database=Data Source=/var/lib/idlegame/Noxy.NET.IdleGame.sqlite", script);
        Assert.Contains("ExecStart=/opt/idlegame/Noxy.NET.IdleGame.API", script);
        Assert.Contains("ASPNETCORE_URLS=http://127.0.0.1:5002", script);
        Assert.DoesNotContain("ffmpeg", script);
        Assert.DoesNotContain("Storage__", script);
        Assert.DoesNotContain("media", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("magpie", script, StringComparison.OrdinalIgnoreCase);
    }
}
