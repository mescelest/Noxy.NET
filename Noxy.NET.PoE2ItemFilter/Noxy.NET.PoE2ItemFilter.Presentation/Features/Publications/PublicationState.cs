using System.Collections.Immutable;
using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

// What the server says about the publications the library is linked with, and what is being done with them.
[FeatureState]
public sealed record PublicationState
{
    // By publication ID.
    public ImmutableDictionary<Guid, PublicationInfo> InfoByID { get; init; } = ImmutableDictionary<Guid, PublicationInfo>.Empty;

    // Asked for and answered. One of these that has no info cannot be seen any more.
    public ImmutableHashSet<Guid> CheckedIDSet { get; init; } = [];

    public bool IsBusy { get; init; }

    // Whose view of the server this is. Null when signed out.
    public (string Address, string? Email)? Account { get; init; }

    // Why the last thing asked did not happen.
    public string? Problem { get; init; }

    public string? PublisherName { get; init; }

    // The server has said what the name is, so none means none is set.
    public bool IsPublisherNameKnown { get; init; }

    // The publish that was asked for went through.
    public bool IsPublished { get; init; }

    // The update the user is looking at.
    public UpdatePreview? Preview { get; init; }
}

// The version a subscription would be brought to, and what that changes.
public sealed record UpdatePreview(Guid LinkID, PublishedPackage Package, string Hash, IReadOnlyList<LibraryDiffEntry> EntryList);
