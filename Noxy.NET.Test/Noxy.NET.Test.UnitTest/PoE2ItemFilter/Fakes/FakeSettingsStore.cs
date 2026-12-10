using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Storage;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// Text goes through the real store; what is saved is kept in memory.
public sealed class FakeSettingsStore : ISettingsStore
{
    private readonly SettingsStore _inner = new(Path.Combine(Path.GetTempPath(), "unused.json"), "C:\\Default");

    public AppSettings Stored { get; set; } = new() { FolderGame = "C:\\Default" };

    public Func<string, bool> ExistingFolderPredicate { get; set; } = _ => true;

    public bool ThrowOnWrite { get; set; }

    public AppSettings Read() => Stored;

    public Task Write(AppSettings settings)
    {
        if (ThrowOnWrite) throw new IOException("disk full");

        Stored = settings;

        return Task.CompletedTask;
    }

    public string Serialize(AppSettings settings) => _inner.Serialize(settings);

    public AppSettings? Deserialize(string json) => _inner.Deserialize(json);

    public bool FolderExists(string folder) => ExistingFolderPredicate(folder);
}
