using System.Text.Json;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class SettingsStoreTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void RoundTrip()
    {
        SettingsStore store = new(Path.Combine(_folder, "settings.json"));
        DeploySettings settings = DeploySettings.Default.WithServer(DeployApp.MediaPlayer, new("host", "work", "linux-x64", 4096, "music.example", "play", 6000) { HostKeySha256 = "SHA256:abc" }) with
        {
            RepoFolder = @"D:\C# Projects\Noxy.NET",
            LoginList = [new("work", @"C:\k\work")]
        };

        store.Save(settings);

        Assert.Equal(JsonSerializer.Serialize(settings), JsonSerializer.Serialize(store.Load()));
    }

    [Fact]
    public void Load_MissingFile_GivesDefaults() => Assert.Equal(JsonSerializer.Serialize(DeploySettings.Default), JsonSerializer.Serialize(new SettingsStore(Path.Combine(_folder, "none.json")).Load()));

    [Fact]
    public void Save_NeverWritesAPassword()
    {
        string path = Path.Combine(_folder, "settings.json");
        new SettingsStore(path).Save(DeploySettings.Default);

        Assert.DoesNotContain("password", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
    }
}
