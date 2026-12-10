using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// How a filter, or a group of one, becomes text in a file and back, and where the copy of the open filter is kept.
public interface IFilterStore
{
    string SerializeFilter(Filter filter);

    // Null when the text is not a filter.
    Filter? DeserializeFilter(string json);

    string SerializeGroup(FilterGroupExport package);

    // Null when the text is not an exported group.
    FilterGroupExport? DeserializeGroup(string json);

    string SerializeBlock(FilterBlockExport package);

    // Null when the text is not an exported block.
    FilterBlockExport? DeserializeBlock(string json);

    // Writes the compiled filter, replacing the file of that name. False, with nothing written, when the folder does not exist. The name has no extension.
    Task<bool> WriteCompiled(string folder, string name, string text);

    // Writes a filter as JSON into the export folder, replacing the file of that name. The name has no extension.
    Task WriteExport(string folder, string name, string json);

    // Makes the folder so that a dialog can open in it. Only inside a folder that exists: a missing game folder is a wrong setting, not one to make.
    void PrepareFolder(string folder);

    Task WriteRecovery(Filter filter);

    // Null when there is no copy, or it cannot be read: a damaged copy never stops the app.
    Task<RecoveryCopy?> ReadRecovery();

    Task DeleteRecovery();
}
