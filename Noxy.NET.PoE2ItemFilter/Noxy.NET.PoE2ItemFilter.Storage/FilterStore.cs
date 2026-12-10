using System.Text.Json;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// JSON text for filters and groups, and the recovery copy as a file in a folder of the app.
public class FilterStore(string folder) : IFilterStore
{
    private const string FileNameRecovery = "recovery.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        ReferenceHandler = ReferenceHandler.Preserve,
        Converters = { new JsonStringEnumConverter() }
    };

    // What is on disk: every part may be missing in a file that was damaged or made by something else.
    // Settable properties, not a constructor: reference metadata cannot be read into constructor parameters.
    private sealed class RecoveryFile
    {
        public Filter? Filter { get; set; }

        public DateTimeOffset? SavedAt { get; set; }
    }

    private string PathRecovery => Path.Combine(folder, FileNameRecovery);

    #region -- Files --

    public string SerializeFilter(Filter filter) => JsonSerializer.Serialize(filter, Options);

    public Filter? DeserializeFilter(string json) => Deserialize<Filter>(json);

    public string SerializeGroup(FilterGroupExport package) => JsonSerializer.Serialize(package, Options);

    public FilterGroupExport? DeserializeGroup(string json) => Deserialize<FilterGroupExport>(json);

    private static T? Deserialize<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<T>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    #endregion -- Files --

    #region -- Recovery copy --

    // One write at a time: two slow writes would share the temporary file.
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    public async Task WriteRecovery(Filter filter)
    {
        await _writeGate.WaitAsync();
        try
        {
            Directory.CreateDirectory(folder);

            // Written beside the copy and moved over it: a crash while writing never leaves half a copy in place.
            string pathTemp = PathRecovery + ".tmp";
            string json = JsonSerializer.Serialize(new RecoveryFile { Filter = filter, SavedAt = DateTimeOffset.UtcNow }, Options);
            await File.WriteAllTextAsync(pathTemp, json);
            File.Move(pathTemp, PathRecovery, overwrite: true);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    public async Task<RecoveryCopy?> ReadRecovery()
    {
        if (!File.Exists(PathRecovery)) return null;

        try
        {
            RecoveryFile? file = Deserialize<RecoveryFile>(await File.ReadAllTextAsync(PathRecovery));

            return file is { Filter: not null, SavedAt: not null } ? new RecoveryCopy(file.Filter, file.SavedAt.Value) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public Task DeleteRecovery()
    {
        // File.Delete throws when the folder is missing; no copy is the same as a deleted one.
        if (File.Exists(PathRecovery)) File.Delete(PathRecovery);

        return Task.CompletedTask;
    }

    #endregion -- Recovery copy --
}
