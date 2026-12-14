using System.Text.Json;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// JSON text for filters and groups, and the recovery copy as a file in a folder of the app.
public class FilterStore(string folder, IBaseTypeCatalog catalog) : IFilterStore
{
    private const string FileNameRecovery = "recovery.json";

    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        ReferenceHandler = ReferenceHandler.Preserve,
        Converters = { new JsonStringEnumConverter(), new BaseTypeJsonConverter(catalog) }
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

    public string SerializeFilter(Filter filter) => JsonSerializer.Serialize(filter, _options);

    public Filter? DeserializeFilter(string json)
    {
        Filter? filter = Deserialize<Filter>(json);

        // Any JSON object reads as an empty filter, a group or block export too, so the file must say it holds groups.
        return filter is not null && HasProperty(json, nameof(Filter.GroupList)) ? filter : null;
    }

    public string SerializeGroup(FilterGroupExport package) => JsonSerializer.Serialize(package, _options);

    public FilterGroupExport? DeserializeGroup(string json)
    {
        FilterGroupExport? package = Deserialize<FilterGroupExport>(json);

        // Any JSON object reads as a package with an empty group, so the file must say it holds one.
        return package is not null && HasProperty(json, nameof(FilterGroupExport.Group)) ? package : null;
    }

    private static bool HasProperty(string json, string name)
    {
        using JsonDocument document = JsonDocument.Parse(json);

        return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty(name, out _);
    }

    private T? Deserialize<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<T>(json, _options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    #endregion -- Files --

    public string SerializeBlock(FilterBlockExport package) => JsonSerializer.Serialize(package, _options);

    public FilterBlockExport? DeserializeBlock(string json) => Deserialize<FilterBlockExport>(json);

    public async Task<bool> WriteCompiled(string folder, string name, string text)
    {
        if (!Directory.Exists(folder)) return false;

        await File.WriteAllTextAsync(Path.Combine(folder, $"{name}.filter"), text);

        return true;
    }

    public async Task WriteExport(string folder, string name, string json)
    {
        PrepareFolder(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, $"{name}.json"), json);
    }

    public void PrepareFolder(string folder)
    {
        if (Directory.Exists(Path.GetDirectoryName(folder))) Directory.CreateDirectory(folder);
    }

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
            string json = JsonSerializer.Serialize(new RecoveryFile { Filter = filter, SavedAt = DateTimeOffset.UtcNow }, _options);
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
