using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// One version of a publication: the published item with everything below it.
public sealed record PublishedPackage(Guid PublicationID, int Version, DateTimeOffset TimePublished, LibraryItemKindEnum RootKind, Guid RootID, LibraryExport Export)
{
    public IReadOnlyList<LibraryItemKey> Keys =>
    [
        .. Export.ColorList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Color, x.Color.ID)),
        .. Export.BlockList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Block, x.ID)),
        .. Export.GroupList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Group, x.ID)),
        .. Export.Filter is { } filter ? new[] { new LibraryItemKey(LibraryItemKindEnum.Filter, filter.ID) } : []
    ];

    public bool HasRoot => Keys.Contains(new(RootKind, RootID));
}
