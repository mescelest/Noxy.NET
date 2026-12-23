using System.Collections.Immutable;
using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

// What was searched for, what was found, and the publication being looked at.
[FeatureState]
public sealed record PublicationSearchState
{
    public PublicationSearch Search { get; init; } = new(string.Empty, null, false, 0);

    public ImmutableList<PublicationInfo> List { get; init; } = [];
    public bool HasMore { get; init; }
    public bool IsSearching { get; init; }

    // Counts what was asked, so that an answer to an earlier question is told from the answer to the last.
    public int RequestNumber { get; init; }

    public Guid? OpeningID { get; init; }
    public OpenedPublication? Opened { get; init; }

    // What getting a publication back would change, while the user decides.
    public RestorePreview? Restore { get; init; }

    // Why the last thing asked did not happen.
    public string? Problem { get; init; }

    // Whose view of the server this is. Null when signed out.
    public (string Address, string? Email)? Account { get; init; }
}

// A publication with the content of its latest version.
public sealed record OpenedPublication(PublicationInfo Info, PublishedPackage Package, string Hash);

// The user's own publication as it would come back, with what that changes here.
public sealed record RestorePreview(PublishedPackage Package, string Hash, IReadOnlyList<LibraryDiffEntry> EntryList);
