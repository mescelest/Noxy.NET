using System.Runtime.CompilerServices;
using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage.Legacy;

[assembly: InternalsVisibleTo("Noxy.NET.Test.UnitTest")]

namespace Noxy.NET.PoE2ItemFilter.Storage;

// JSON text for library items and exports, and the recovery copy as a file in a folder of the app.
public class FilterStore(string folder, IBaseTypeCatalog catalog) : IFilterStore
{
    private const string FileNameRecovery = "recovery.json";

    private readonly JsonSerializerOptions _options = StoreJson.Options(catalog);

    // What is on disk: every part may be missing in a file that was damaged or made by something else.
    // Settable properties, not a constructor: reference metadata cannot be read into constructor parameters.
    private sealed class RecoveryFile
    {
        public Library? Library { get; set; }

        // Read by the JSON reader, never assigned in code.
        // ReSharper disable once UnusedAutoPropertyAccessor.Local
        public LegacyFilter? Filter { get; set; }

        public DateTimeOffset? SavedAt { get; set; }
    }

    private string PathRecovery => Path.Combine(folder, FileNameRecovery);

    #region -- Files --

    public string SerializeExport(LibraryExport export) => JsonSerializer.Serialize(export, _options);

    // The kind of file is told by a property it must have, as every kind reads from any JSON object: BlockList the new kind, GroupList the old filter, Group the old group, Block the old block.
    public LibraryExport? ReadFilterFile(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            if (HasProperty(json, nameof(LibraryExport.BlockList))) return Deserialize<LibraryExport>(json) is { IsEmpty: false } export ? export : null;
            if (DeserializeLegacyFilter(json) is { } filter) return LegacyFilterReader.FromFilter(filter);
            if (DeserializeLegacyGroup(json) is { } group) return LegacyFilterReader.FromGroup(group);
            if (Deserialize<LegacyBlockExport>(json) is { Block: not null } block) return LegacyFilterReader.FromBlock(block);

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Any JSON object reads as an empty filter, a group or block export too, so the file must say it holds groups.
    internal LegacyFilter? DeserializeLegacyFilter(string json)
    {
        LegacyFilter? filter = Deserialize<LegacyFilter>(json);

        return filter is not null && HasProperty(json, nameof(LegacyFilter.GroupList)) ? filter : null;
    }

    // Any JSON object reads as a package with an empty group, so the file must say it holds one.
    internal LegacyGroupExport? DeserializeLegacyGroup(string json)
    {
        LegacyGroupExport? package = Deserialize<LegacyGroupExport>(json);

        return package is not null && HasProperty(json, nameof(LegacyGroupExport.Group)) ? package : null;
    }

    internal LegacyBlockExport? DeserializeLegacyBlock(string json) => Deserialize<LegacyBlockExport>(json);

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

    public async Task<bool> WriteCompiled(string targetFolder, string name, string text)
    {
        if (!Directory.Exists(targetFolder)) return false;

        await File.WriteAllTextAsync(Path.Combine(targetFolder, $"{name}.filter"), text);

        return true;
    }

    public async Task WriteExport(string targetFolder, string name, string json)
    {
        PrepareFolder(targetFolder);
        await File.WriteAllTextAsync(Path.Combine(targetFolder, $"{name}.json"), json);
    }

    public void PrepareFolder(string targetFolder)
    {
        if (Directory.Exists(Path.GetDirectoryName(targetFolder))) Directory.CreateDirectory(targetFolder);
    }

    #region -- Recovery copy --

    // One write at a time: two slow writes would share the temporary file.
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    public async Task WriteRecovery(Library library)
    {
        await _writeGate.WaitAsync();
        try
        {
            Directory.CreateDirectory(folder);

            // Written beside the copy and moved over it: a crash while writing never leaves half a copy in place.
            string pathTemp = PathRecovery + ".tmp";
            string json = JsonSerializer.Serialize(new RecoveryFile { Library = library, SavedAt = DateTimeOffset.UtcNow }, _options);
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
            if (file?.SavedAt is not { } savedAt) return null;
            if (file.Library is not null) return new RecoveryCopy(file.Library, savedAt);

            // A copy of the old kind: its filter becomes the library.
            return file.Filter is { } filter ? new RecoveryCopy(new Library().Merge(LegacyFilterReader.FromFilter(filter)), savedAt) : null;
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
