using Noxy.NET.PoE2ItemFilter.Application.Interfaces;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

public sealed class FakeFileDialogs : IFileDialogs
{
    public string? TextToOpen { get; set; }

    public List<string> TextListToOpen { get; set; } = [];

    public string? FolderToPick { get; set; }

    public bool SaveResult { get; set; } = true;

    public bool ThrowOnSave { get; set; }

    public bool ThrowOnOpen { get; set; }

    public List<(string Name, string Extension, string Content)> SavedList { get; } = [];

    // The folder each dialog was asked to open in.
    public List<string> FolderList { get; } = [];

    public Task<string?> OpenText(string title, string extension, string folder)
    {
        FolderList.Add(folder);

        if (ThrowOnOpen) throw new IOException("file is locked");

        return Task.FromResult(TextToOpen);
    }

    public Task<List<string>> OpenTextList(string title, string extension, string folder)
    {
        FolderList.Add(folder);

        if (ThrowOnOpen) throw new IOException("file is locked");

        return Task.FromResult(TextListToOpen);
    }

    public Task<string?> PickFolder(string title, string folder)
    {
        FolderList.Add(folder);

        return Task.FromResult(FolderToPick);
    }

    public Task<bool> SaveText(string suggestedName, string extension, string content, string folder)
    {
        FolderList.Add(folder);

        if (ThrowOnSave) throw new IOException("file is locked");

        SavedList.Add((suggestedName, extension, content));

        return Task.FromResult(SaveResult);
    }
}
