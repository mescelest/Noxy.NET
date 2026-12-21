using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.PoE2ItemFilter.Storage;

public class PackageCodec(IBaseTypeCatalog catalog) : IPackageCodec
{
    private readonly JsonSerializerOptions _options = new(StoreJson.Options(catalog)) { WriteIndented = false };

    public string Write(LibraryExport export) => JsonSerializer.Serialize(export, _options);

    public LibraryExport? Read(string json)
    {
        try
        {
            LibraryExport? export = JsonSerializer.Deserialize<LibraryExport>(json, _options);

            return export is not null && IsWhole(export) ? export : null;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    public string HashOf(LibraryExport export) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Write(export))));

    public bool IsValid(string json, LibraryItemKindEnum rootKind, Guid rootID)
    {
        if (rootKind is not (LibraryItemKindEnum.Color or LibraryItemKindEnum.Block or LibraryItemKindEnum.Group or LibraryItemKindEnum.Filter)) return false;
        if (Read(json) is not { } export) return false;

        List<Guid> idList = IDList(export);
        if (idList.Distinct().Count() != idList.Count) return false;

        // What the root needs is all there is: the same number, and nothing missing.
        Library library = new Library().Merge(export);
        if (!library.Contains(rootKind, rootID)) return false;

        LibraryClosureResult closure = library.ClosureOf(rootKind, rootID);

        return closure.MissingList.Count == 0 && IDList(closure.Export).Count == idList.Count;
    }

    // A file can say null where the types say there is something.
    private static bool IsWhole(LibraryExport export)
    {
        // A file can say null for a list or for what is in it, whatever the types say.
        return IsListWhole(export.ColorList, x => x?.Color is not null) && IsListWhole(export.BlockList, x => x is not null) && IsListWhole(export.GroupList, x => x is not null);
    }

    private static bool IsListWhole<T>(IEnumerable<T?>? list, Func<T?, bool> isWhole) where T : class => list is not null && list.All(isWhole);

    private static List<Guid> IDList(LibraryExport export)
    {
        return [.. export.ColorList.Select(x => x.Color.ID), .. export.BlockList.Select(x => x.ID), .. export.GroupList.Select(x => x.ID), .. export.Filter is { } filter ? new[] { filter.ID } : []];
    }
}
