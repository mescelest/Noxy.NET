using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// How library items become text in a file and back, and where the recovery copy of the library is kept.
public interface IFilterStore
{
    // A library item with what it needs, as a file's text.
    string SerializeExport(LibraryExport export);

    // The library items a file holds: a file of this kind, or an old filter, group or block file. Null when the text is none of these.
    LibraryExport? ReadFilterFile(string json);

    // Writes the compiled filter, replacing the file of that name. False, with nothing written, when the folder does not exist. The name has no extension.
    Task<bool> WriteCompiled(string targetFolder, string name, string text);

    // Writes a filter as JSON into the export folder, replacing the file of that name. The name has no extension.
    Task WriteExport(string targetFolder, string name, string json);

    // Makes the folder so that a dialog can open in it. Only inside a folder that exists: a missing game folder is a wrong setting, not one to make.
    void PrepareFolder(string targetFolder);

    Task WriteRecovery(Library library);

    // Null when there is no copy, or it cannot be read: a damaged copy never stops the app.
    Task<RecoveryCopy?> ReadRecovery();

    Task DeleteRecovery();
}
