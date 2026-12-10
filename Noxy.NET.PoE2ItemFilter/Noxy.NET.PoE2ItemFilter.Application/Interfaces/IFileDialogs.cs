namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The dialogs of the system for a file the user picks or names. A dialog that is cancelled changes nothing.
public interface IFileDialogs
{
    // The text of the file the user picked, or null when the user cancelled. The extension has no dot. The dialog opens in the folder, if it exists.
    Task<string?> OpenText(string title, string extension, string folder);

    // The texts of the files the user picked, several at a time; empty when the user cancelled.
    Task<List<string>> OpenTextList(string title, string extension, string folder);

    // The folder the user picked, or null when the user cancelled.
    Task<string?> PickFolder(string title, string folder);

    // Writes the text to the file the user named. False when the user cancelled. The extension has no dot.
    Task<bool> SaveText(string suggestedName, string extension, string content, string folder);
}
