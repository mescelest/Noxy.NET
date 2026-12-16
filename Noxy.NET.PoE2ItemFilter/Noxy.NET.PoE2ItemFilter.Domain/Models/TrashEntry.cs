using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A deleted library item with what pointed at it. Exactly one of the item properties is set, the one the kind names.
public record TrashEntry : FilterEntity
{
    public LibraryItemKindEnum Kind { get; init; }
    public DateTimeOffset TrashedAt { get; init; } = DateTimeOffset.UtcNow;

    // Where the item stood in its list.
    public int Index { get; init; }

    public FilterColorTypeEnum ColorType { get; init; }
    public FilterColor? Color { get; init; }
    public FilterBlock? Block { get; init; }
    public LibraryGroup? Group { get; init; }
    public Filter? Filter { get; init; }

    [AllowNull]
    public IReadOnlyList<TrashLink> LinkList { get; init => field = value?.ToImmutableList() ?? ImmutableList<TrashLink>.Empty; } = ImmutableList<TrashLink>.Empty;

    // What the user called the deleted item.
    [JsonIgnore]
    public string Name => Kind switch
    {
        LibraryItemKindEnum.Color => Color!.Name,
        LibraryItemKindEnum.Block => Block!.Name,
        LibraryItemKindEnum.Group => Group!.Name,
        LibraryItemKindEnum.Filter => Filter!.Name,
        LibraryItemKindEnum.Link => throw new InvalidOperationException("A link never goes to the trash."),
        _ => throw new InvalidOperationException($"{Kind} is not a kind of library item.")
    };

    // The ID of the deleted item.
    [JsonIgnore]
    public Guid ItemID => Kind switch
    {
        LibraryItemKindEnum.Color => Color!.ID,
        LibraryItemKindEnum.Block => Block!.ID,
        LibraryItemKindEnum.Group => Group!.ID,
        LibraryItemKindEnum.Filter => Filter!.ID,
        LibraryItemKindEnum.Link => throw new InvalidOperationException("A link never goes to the trash."),
        _ => throw new InvalidOperationException($"{Kind} is not a kind of library item.")
    };
}
