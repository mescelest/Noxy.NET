using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// Text goes through the real store; the recovery copy is kept in memory and every call is counted.
public sealed class FakeFilterStore : IFilterStore
{
    private readonly FilterStore _inner = new(Path.GetTempPath(), new FakeBaseTypeCatalog(SampleGameData.Seed));

    public RecoveryCopy? Copy { get; set; }

    public int DeleteCount { get; private set; }

    public List<Library> WrittenList { get; } = [];

    public bool ThrowOnWrite { get; set; }

    public string SerializeExport(LibraryExport export) => _inner.SerializeExport(export);

    public LibraryExport? ReadFilterFile(string json) => _inner.ReadFilterFile(json);

    public bool GameFolderExists { get; set; } = true;

    public bool ThrowOnWriteCompiled { get; set; }

    public List<(string Folder, string Name, string Text)> CompiledList { get; } = [];

    public List<string> PreparedList { get; } = [];

    public Task<bool> WriteCompiled(string folder, string name, string text)
    {
        if (ThrowOnWriteCompiled) throw new IOException("file is locked");
        if (!GameFolderExists) return Task.FromResult(false);

        CompiledList.Add((folder, name, text));

        return Task.FromResult(true);
    }

    public void PrepareFolder(string folder) => PreparedList.Add(folder);

    public List<(string Folder, string Name, string Json)> ExportList { get; } = [];

    public Task WriteExport(string folder, string name, string json)
    {
        ExportList.Add((folder, name, json));

        return Task.CompletedTask;
    }

    public Task WriteRecovery(Library library)
    {
        if (ThrowOnWrite) throw new IOException("disk full");

        WrittenList.Add(library);
        Copy = new(library, DateTimeOffset.UtcNow);

        return Task.CompletedTask;
    }

    public Task<RecoveryCopy?> ReadRecovery() => Task.FromResult(Copy);

    public Task DeleteRecovery()
    {
        DeleteCount++;
        Copy = null;

        return Task.CompletedTask;
    }
}
