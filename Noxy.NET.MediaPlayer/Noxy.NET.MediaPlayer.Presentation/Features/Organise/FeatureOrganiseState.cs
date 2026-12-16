using System.ComponentModel;
using Fluxor;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Shared.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Organise;

[FeatureState]
public record FeatureOrganiseState
{
    public MetadataKindEnum Tab { get; init; } = MetadataKindEnum.Artist;
    public string Search { get; init; } = string.Empty;
    public LibrarySortEnum Sort { get; init; } = LibrarySortEnum.Title;
    public bool Descending { get; init; }

    // The ticked media files, at most OrganiseSelectionLimit of them.
    public RowSelection Selection { get; init; } = RowSelection.WithLimit(PresentationConstants.OrganiseSelectionLimit);

    public MetadataFilter ArtistFilter { get; init; }
    public MetadataFilter AlbumFilter { get; init; }
    public MetadataFilter GenreFilter { get; init; }

    public bool HasFilter => ArtistFilter.IsSet || AlbumFilter.IsSet || GenreFilter.IsSet;

    public MetadataFilter FilterOf(MetadataKindEnum kind)
    {
        return kind switch
        {
            MetadataKindEnum.Artist => ArtistFilter,
            MetadataKindEnum.Album => AlbumFilter,
            MetadataKindEnum.Genre => GenreFilter,
            _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(MetadataKindEnum))
        };
    }
}
