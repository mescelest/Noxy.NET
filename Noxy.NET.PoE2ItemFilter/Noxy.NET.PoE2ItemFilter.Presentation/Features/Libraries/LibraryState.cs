using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

// The library of the user, and which of its filters is open. Until the saved library has been read there is a starter one, so the screens are never without a filter.
[FeatureState]
public record LibraryState
{
    public LibraryState()
    {
        Library = Library.Starter();
        Starter = Library;
        OpenFilterID = Library.FilterList[0].ID;
    }

    public Library Library { get; init; }

    // Null when the library has no filter.
    public Guid? OpenFilterID { get; init; }

    public bool IsLoading { get; init; } = true;

    // Why the library could not be read; editing stays closed until it can.
    public string? LoadProblem { get; init; }

    // The one the app started with, to tell whether anything has been done with it.
    public Library Starter { get; init; }

    // The same state for the same library, so an edit that changes nothing is no change to anyone. An edit of what is read-only changes nothing.
    public LibraryState WithLibrary(Library library) => ReferenceEquals(Library, library) || !LibraryGuard.AllowsEdit(Library, library) ? this : this with { Library = library };

    public Filter? OpenFilter => OpenFilterID is { } id && Library.TryGetFilter(id, out Filter? filter) ? filter : null;
}
