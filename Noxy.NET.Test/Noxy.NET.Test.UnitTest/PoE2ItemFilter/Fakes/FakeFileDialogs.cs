using Noxy.NET.PoE2ItemFilter.Application.Interfaces;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

public sealed class FakeFileDialogs : IFileDialogs
{
    public string? TextToOpen { get; set; }

    public bool SaveResult { get; set; } = true;

    public bool ThrowOnSave { get; set; }

    public List<(string Name, string Extension, string Content)> SavedList { get; } = [];

    public Task<string?> OpenText(string title, string extension) => Task.FromResult(TextToOpen);

    public Task<bool> SaveText(string suggestedName, string extension, string content)
    {
        if (ThrowOnSave) throw new IOException("file is locked");

        SavedList.Add((suggestedName, extension, content));

        return Task.FromResult(SaveResult);
    }
}
