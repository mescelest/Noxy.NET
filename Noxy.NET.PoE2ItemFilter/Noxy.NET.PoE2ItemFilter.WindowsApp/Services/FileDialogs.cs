using System.Text;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.Shared.Windows;

namespace Noxy.NET.PoE2ItemFilter.WindowsApp.Services;

// The dialogs of Windows, and the reading and writing of what is picked in them.
public class FileDialogs : IFileDialogs
{
    public async Task<string?> OpenText(string title, string extension, string folder)
    {
        string? path = await ShellFileDialog.PickFile(folder, extension, title);

        return path is null ? null : await File.ReadAllTextAsync(path, Encoding.UTF8);
    }

    public async Task<List<string>> OpenTextList(string title, string extension, string folder)
    {
        List<string> textList = [];
        foreach (string path in await ShellFileDialog.PickFiles(folder, extension, title))
        {
            textList.Add(await File.ReadAllTextAsync(path, Encoding.UTF8));
        }

        return textList;
    }

    public Task<string?> PickFolder(string title, string folder) => ShellFileDialog.PickFolder(folder, title);

    public async Task<bool> SaveText(string suggestedName, string extension, string content, string folder)
    {
        string? path = await ShellFileDialog.PickSaveFile(suggestedName, extension, folder);
        if (path is null) return false;

        await File.WriteAllTextAsync(path, content, new UTF8Encoding(false));

        return true;
    }
}
