using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// A library as the separate items the server keeps, and back. The trash is not among them: it stays on the device.
public class LibraryItemCodec(IBaseTypeCatalog catalog)
{
    private readonly JsonSerializerOptions _options = StoreJson.Options(catalog);

    public IReadOnlyList<LibraryItem> ToItems(Library library)
    {
        return
        [
            .. library.ColorCollection.SelectMany(pair => pair.Value.Select(color => ToItem(LibraryItemKindEnum.Color, color.ID, new FilterColorExport(pair.Key, color)))),
            .. library.BlockList.Select(x => ToItem(LibraryItemKindEnum.Block, x.ID, x)),
            .. library.GroupList.Select(x => ToItem(LibraryItemKindEnum.Group, x.ID, x)),
            .. library.FilterList.Select(x => ToItem(LibraryItemKindEnum.Filter, x.ID, x)),
            .. library.LinkList.Select(x => ToItem(LibraryItemKindEnum.Link, x.ID, x))
        ];
    }

    // The items keep no order of their lists, so they come back in the order their IDs were made in.
    public Library FromItems(IEnumerable<LibraryItem> itemList)
    {
        Library library = new();

        foreach (LibraryItem item in itemList.Where(x => !x.IsDeleted).OrderBy(x => x.ItemID))
        {
            library = item.Kind switch
            {
                LibraryItemKindEnum.Color => WithColor(library, Read<FilterColorExport>(item)),
                LibraryItemKindEnum.Block => library.WithBlock(Read<FilterBlock>(item)),
                LibraryItemKindEnum.Group => library.WithGroup(Read<LibraryGroup>(item)),
                LibraryItemKindEnum.Filter => library.WithFilter(Read<Filter>(item)),
                LibraryItemKindEnum.Link => library.WithLink(Read<LibraryLink>(item)),
                _ => throw new InvalidOperationException($"{item.Kind} is not a kind of library item.")
            };
        }

        return library;
    }

    // What has to be sent to turn the first set of items into the second.
    public IReadOnlyList<LibraryItem> ChangesBetween(IReadOnlyList<LibraryItem> before, IReadOnlyList<LibraryItem> after)
    {
        Dictionary<(LibraryItemKindEnum, Guid), LibraryItem> old = before.ToDictionary(x => (x.Kind, x.ItemID));
        HashSet<(LibraryItemKindEnum, Guid)> kept = [.. after.Select(x => (x.Kind, x.ItemID))];

        return
        [
            .. after.Where(x => !old.TryGetValue((x.Kind, x.ItemID), out LibraryItem? previous) || previous != x),
            .. before.Where(x => !x.IsDeleted && !kept.Contains((x.Kind, x.ItemID))).Select(x => new LibraryItem(x.Kind, x.ItemID, null, true))
        ];
    }

    // A deleted item has no JSON; any other has the JSON of an item of its kind with its ID.
    public bool IsValid(LibraryItem item)
    {
        if (!Enum.IsDefined(item.Kind)) return false;
        if (item.IsDeleted || item.Json is null) return item.IsDeleted && item.Json is null;

        try
        {
            FilterEntity? entity = item.Kind switch
            {
                LibraryItemKindEnum.Color => JsonSerializer.Deserialize<FilterColorExport>(item.Json, _options)?.Color,
                LibraryItemKindEnum.Block => JsonSerializer.Deserialize<FilterBlock>(item.Json, _options),
                LibraryItemKindEnum.Group => JsonSerializer.Deserialize<LibraryGroup>(item.Json, _options),
                LibraryItemKindEnum.Filter => JsonSerializer.Deserialize<Filter>(item.Json, _options),
                LibraryItemKindEnum.Link => JsonSerializer.Deserialize<LibraryLink>(item.Json, _options),
                _ => throw new InvalidOperationException($"{item.Kind} is not a kind of library item.")
            };

            return entity?.ID == item.ItemID;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }

    private LibraryItem ToItem<T>(LibraryItemKindEnum kind, Guid id, T value) => new(kind, id, JsonSerializer.Serialize(value, _options), false);

    private T Read<T>(LibraryItem item) where T : class
    {
        return JsonSerializer.Deserialize<T>(item.Json!, _options) ?? throw new JsonException($"The item {item.ItemID} is empty.");
    }

    private static Library WithColor(Library library, FilterColorExport export) => library.WithColor(export.Type, export.Color);
}
