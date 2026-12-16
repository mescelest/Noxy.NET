using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// Ties items of the library to a publication: the one they were published as, or the one they were taken from.
public record LibraryLink : FilterEntity
{
    public Guid PublicationID { get; init; }
    public PublicationRoleEnum Role { get; init; }

    // The version the items are of, and when that was published.
    public int Version { get; init; }
    public DateTimeOffset VersionTime { get; init; }

    // The item that was published.
    public LibraryItemKindEnum RootKind { get; init; }
    public Guid RootID { get; init; }

    // The root and everything below it in that version.
    [AllowNull]
    public IReadOnlyList<LibraryItemKey> ItemList { get; init => field = value?.ToImmutableList() ?? ImmutableList<LibraryItemKey>.Empty; } = ImmutableList<LibraryItemKey>.Empty;

    // Of the content of that version, to tell whether the items changed since.
    public string Hash { get; init; } = string.Empty;

    public bool Holds(LibraryItemKindEnum kind, Guid id) => ItemList.Any(x => x.Kind == kind && x.ID == id);
}
