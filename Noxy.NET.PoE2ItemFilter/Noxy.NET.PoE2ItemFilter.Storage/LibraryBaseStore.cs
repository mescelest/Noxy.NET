using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// library.base.json, beside the library.
public class LibraryBaseStore(string folder)
{
    private const string FileName = "library.base.json";

    private string PathBase => Path.Combine(folder, FileName);

    // Null when there is none, or the file is not one: the server's library is then taken, with a copy of what was here.
    public async Task<LibraryBase?> Read()
    {
        if (!File.Exists(PathBase)) return null;

        try
        {
            return JsonSerializer.Deserialize<LibraryBase>(await File.ReadAllTextAsync(PathBase).ConfigureAwait(false));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public async Task Write(LibraryBase value)
    {
        Directory.CreateDirectory(folder);

        string pathTemp = PathBase + ".tmp";
        await File.WriteAllTextAsync(pathTemp, JsonSerializer.Serialize(value)).ConfigureAwait(false);
        File.Move(pathTemp, PathBase, overwrite: true);
    }

    public void Delete()
    {
        if (File.Exists(PathBase)) File.Delete(PathBase);
    }
}
