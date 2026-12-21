using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class DeployAppTest
{
    private const string Repo = @"C:\repo";

    [Fact]
    public void MediaPlayer_KeepsItsOldNamesAndPaths()
    {
        RepoPaths paths = new(Repo, DeployApp.MediaPlayer);

        Assert.Equal(Path.Combine(Repo, "Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.API"), paths.Api);
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.Persistence"), paths.Persistence);
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.WindowsApp", "Noxy.NET.MediaPlayer.WindowsApp.csproj"), paths.WindowsAppProject);
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.MediaPlayer", "deploy", "installer", "NoxyPlayer.iss"), paths.InstallerScript);
        Assert.Equal("Noxy.NET.MediaPlayer.sqlite", DeployApp.MediaPlayer.DatabaseFile);
        Assert.Equal(["ffmpeg"], DeployApp.MediaPlayer.PackageList);
        Assert.True(DeployApp.MediaPlayer.HasMedia);
        Assert.True(DeployApp.MediaPlayer.HasPhone);
    }

    [Fact]
    public void Magpie_UsesTheServerPersistenceAndItsOwnNames()
    {
        RepoPaths paths = new(Repo, DeployApp.Magpie);

        Assert.Equal(Path.Combine(Repo, "Noxy.NET.PoE2ItemFilter", "Noxy.NET.PoE2ItemFilter.API"), paths.Api);
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.PoE2ItemFilter", "Noxy.NET.PoE2ItemFilter.ServerPersistence"), paths.Persistence);
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.PoE2ItemFilter", "deploy", "installer", "Magpie.iss"), paths.InstallerScript);
        Assert.Equal("Noxy.NET.PoE2ItemFilter.API", DeployApp.Magpie.ApiBinary);
        Assert.Equal("Magpie.exe", DeployApp.Magpie.ExeName);
        Assert.Empty(DeployApp.Magpie.PackageList);
        Assert.False(DeployApp.Magpie.HasMedia);
        Assert.False(DeployApp.Magpie.HasPhone);
        Assert.Throws<InvalidOperationException>(() => paths.AndroidAppProject);
    }

    [Fact]
    public void Find_ByKey()
    {
        Assert.Equal(DeployApp.Magpie, DeployApp.Find("magpie"));
        Assert.Null(DeployApp.Find("nope"));
    }

    [Fact]
    public void ServerFor_GivesEachAppItsOwnServer_EvenOnAnotherMachine()
    {
        DeploySettings settings = DeploySettings.Default
            .WithServer(DeployApp.MediaPlayer, new("10.0.0.2", "pi", "linux-arm64", 900, "music.example.com", "mediaplayer", 5000))
            .WithServer(DeployApp.Magpie, new("10.0.0.7", "deploy", "linux-x64", 4000, "filter.example.com", "magpie", 5001));

        ServerSettings media = settings.ServerFor(DeployApp.MediaPlayer);
        ServerSettings magpie = settings.ServerFor(DeployApp.Magpie);

        Assert.Equal(("10.0.0.2", "pi", "linux-arm64"), (media.Address, media.User, media.Runtime));
        Assert.Equal(("10.0.0.7", "deploy", "linux-x64"), (magpie.Address, magpie.User, magpie.Runtime));
        Assert.Equal(("filter.example.com", "magpie", 5001), (magpie.Domain, magpie.Service, magpie.Port));
        Assert.Equal(DeployApp.Magpie, magpie.App);
        Assert.Equal("/var/lib/magpie/Noxy.NET.PoE2ItemFilter.sqlite", magpie.RemoteDb);
        Assert.Equal("/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite", media.RemoteDb);
    }

    [Fact]
    public void ServerFor_AnAppWithNoServerYet_HasItsOwnDefaults()
    {
        ServerSettings magpie = DeploySettings.Default.ServerFor(DeployApp.Magpie);
        ServerSettings media = DeploySettings.Default.ServerFor(DeployApp.MediaPlayer);

        Assert.Equal(("", "magpie", 5001), (magpie.Address, magpie.Service, magpie.Port));
        Assert.Equal(("", "mediaplayer", 5000), (media.Address, media.Service, media.Port));
    }

    [Fact]
    public void WithServer_ChangesOnlyThatAppsServer()
    {
        DeploySettings settings = DeploySettings.Default.WithServer(DeployApp.Magpie, new("10.0.0.7", "deploy", "", 0, "", "magpie", 5001));

        Assert.Equal("10.0.0.7", settings.ServerFor(DeployApp.Magpie).Address);
        Assert.Equal("", settings.ServerFor(DeployApp.MediaPlayer).Address);
    }

    [Fact]
    public void KeyFileFor_IsTheKeyOfTheLoginForTheServersUser_OrTheDefaultKeyWhenThereIsNone()
    {
        DeploySettings settings = DeploySettings.Default with { LoginList = [new("home", @"C:\k\home"), new("work", @"C:\k\work")] };
        settings = settings.WithServer(DeployApp.MediaPlayer, settings.ServerFor(DeployApp.MediaPlayer) with { User = "work" })
            .WithServer(DeployApp.Magpie, settings.ServerFor(DeployApp.Magpie) with { User = "nobody" });

        Assert.Equal(@"C:\k\work", settings.KeyFileFor(DeployApp.MediaPlayer));
        Assert.Equal(Login.Default.KeyFile, settings.KeyFileFor(DeployApp.Magpie));
    }

    [Fact]
    public void FoldersFor_DefaultsPerApp_AndKeepsWhatWasSet()
    {
        AppFolders magpie = DeploySettings.Default.FoldersFor(DeployApp.Magpie);

        Assert.EndsWith(Path.Combine("Programs", "Magpie"), magpie.InstallFolder);
        Assert.NotEqual(DeploySettings.Default.FoldersFor(DeployApp.MediaPlayer), magpie);

        DeploySettings settings = DeploySettings.Default.WithFolders(DeployApp.Magpie, magpie.With(FolderKindEnum.Apk, @"D:\out"));

        Assert.Equal(@"D:\out", settings.FoldersFor(DeployApp.Magpie).Of(FolderKindEnum.Apk));
        Assert.Equal(DeploySettings.Default.FoldersFor(DeployApp.MediaPlayer), settings.FoldersFor(DeployApp.MediaPlayer));
    }

    [Fact]
    public void Settings_SurviveTheFile_AndTheFileHasNoAppObject()
    {
        string path = Path.Combine(Path.GetTempPath(), $"deploy-settings-{Guid.NewGuid():N}.json");
        try
        {
            SettingsStore store = new(path);
            DeploySettings saved = DeploySettings.Default with { LoginList = [new("work", @"C:\k\work")] };
            saved = saved.WithServer(DeployApp.Magpie, new("10.0.0.7", "work", "linux-x64", 4000, "", "magpie", 5001) { HostKeySha256 = "SHA256:abc" })
                .WithFolders(DeployApp.Magpie, new(@"D:\i", @"D:\s", @"D:\a"));

            store.Save(saved);
            DeploySettings loaded = store.Load();

            Assert.DoesNotContain("\"App\"", File.ReadAllText(path));
            Assert.Equal(saved.ServerFor(DeployApp.Magpie), loaded.ServerFor(DeployApp.Magpie));
            Assert.Equal(saved.LoginList, loaded.LoginList);
            Assert.Equal(new AppFolders(@"D:\i", @"D:\s", @"D:\a"), loaded.FoldersFor(DeployApp.Magpie));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
