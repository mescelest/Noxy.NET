using System.Text.Json.Serialization;

namespace Noxy.NET.PoE2ItemFilter.Application.Models;

// What the user has set up about Magpie itself, as opposed to a filter.
public sealed record AppSettings
{
    private static string FolderExportName => ApplicationTexts.Magpie;

    // Where the game reads filters from.
    public required string FolderGame { get; init; }

    // The export folder the user chose; null while it follows the game folder.
    public string? FolderExportOwn { get; init; }

    // Compile and save writes the filter as JSON into the export folder as well.
    public bool IsExportingOnSave { get; init; }

    [JsonIgnore]
    public string FolderExport => FolderExportOwn ?? FolderExportDefault;

    private string FolderExportDefault => Path.Combine(FolderGame, FolderExportName);

    // Choosing the folder that would be used anyway is no choice of its own, so it keeps following the game folder.
    public AppSettings WithFolderExport(string folder) => this with { FolderExportOwn = string.Equals(folder, FolderExportDefault, StringComparison.OrdinalIgnoreCase) ? null : folder };

    // These settings with those of a file, which may come from another PC: a folder is only taken over when it exists here.
    public AppSettingsImport Import(AppSettings other, Func<string, bool> folderExists)
    {
        AppSettings result = this with { IsExportingOnSave = other.IsExportingOnSave };
        List<string> skippedList = [];

        if (folderExists(other.FolderGame)) result = result with { FolderGame = other.FolderGame };
        else skippedList.Add(ApplicationTexts.PathOfExile2Folder);

        if (other.FolderExportOwn is { } folderExport)
        {
            if (folderExists(folderExport)) result = result with { FolderExportOwn = folderExport };
            else skippedList.Add(ApplicationTexts.ExportFolder);
        }

        return new(result, skippedList);
    }
}
