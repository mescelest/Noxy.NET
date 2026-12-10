using Noxy.NET.PoE2ItemFilter.Application.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// Where the settings are kept, and how they become text in a file and back.
public interface ISettingsStore
{
    // The defaults when there are no settings yet, or they cannot be read.
    AppSettings Read();

    Task Write(AppSettings settings);

    string Serialize(AppSettings settings);

    // Null when the text is not settings.
    AppSettings? Deserialize(string json);

    bool FolderExists(string folder);
}
