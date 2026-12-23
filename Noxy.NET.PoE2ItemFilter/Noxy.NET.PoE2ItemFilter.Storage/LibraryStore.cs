using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// The library as one JSON file in a folder of the app, next to the recovery copy.
public class LibraryStore(string folder, IFilterStore filterStore, IBaseTypeCatalog catalog) : ILibraryStore
{
    private const string FileName = "library.json";
    private const string FileNameDamaged = "library.damaged.json";

    // Another program (a backup, a virus scan) usually lets go of the file within a moment.
    private const int ReadAttempts = 3;
    private const int ReadDelayMilliseconds = 100;

    private readonly JsonSerializerOptions _options = StoreJson.Options(catalog);

    // One write at a time: two slow writes would share the temporary file.
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    private string PathLibrary => Path.Combine(folder, FileName);

    public async Task<Library> Read()
    {
        if (!File.Exists(PathLibrary)) return await Migrate();

        try
        {
            Library? library = JsonSerializer.Deserialize<Library>(await ReadText().ConfigureAwait(false), _options);
            if (library is not null) return library;
        }
        catch (JsonException)
        {
            // Falls through: the file is not a library.
        }

        KeepDamaged();

        return new Library();
    }

    // A file that cannot be read throws, and is not passed on as an empty library, which would be written over it.
    private async Task<string> ReadText()
    {
        for (int attempt = 1;; attempt++)
        {
            try
            {
                return await File.ReadAllTextAsync(PathLibrary).ConfigureAwait(false);
            }
            catch (IOException) when (attempt < ReadAttempts)
            {
                await Task.Delay(ReadDelayMilliseconds).ConfigureAwait(false);
            }
        }
    }

    // The file as it is, under a name of its own: it is about to be replaced by the server's.
    public void KeepCopy()
    {
        if (!File.Exists(PathLibrary)) return;

        string path = Path.Combine(folder, "library.before-sync.json");
        for (int i = 2; File.Exists(path); i++) path = Path.Combine(folder, $"library.before-sync-{i}.json");

        File.Copy(PathLibrary, path);
    }

    public async Task Write(Library library)
    {
        await _writeGate.WaitAsync();
        try
        {
            Directory.CreateDirectory(folder);

            // Written beside the file and moved over it: a crash while writing never leaves half a library in place.
            string pathTemp = PathLibrary + ".tmp";
            await File.WriteAllTextAsync(pathTemp, JsonSerializer.Serialize(library, _options));
            File.Move(pathTemp, PathLibrary, overwrite: true);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    // A first run with a recovery copy (of the old kind too, which the filter store reads as a library): it becomes the library, which is written. The copy stays until the library is written again.
    private async Task<Library> Migrate()
    {
        if (await filterStore.ReadRecovery() is not { } copy) return new Library();

        await Write(copy.Library);

        return copy.Library;
    }

    // The damaged file under a name of its own, so the next write does not take its place.
    private void KeepDamaged()
    {
        string path = Path.Combine(folder, FileNameDamaged);
        for (int i = 2; File.Exists(path); i++) path = Path.Combine(folder, $"library.damaged-{i}.json");

        File.Move(PathLibrary, path);
    }
}
