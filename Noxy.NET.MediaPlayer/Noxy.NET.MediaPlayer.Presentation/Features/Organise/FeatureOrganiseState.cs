using System.ComponentModel;
using Fluxor;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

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

    public Guid? ArtistFilterID { get; init; }
    public Guid? AlbumFilterID { get; init; }
    public Guid? GenreFilterID { get; init; }

    public bool HasFilter => ArtistFilterID is not null || AlbumFilterID is not null || GenreFilterID is not null;

    public Guid? FilterOf(MetadataKindEnum kind)
    {
        return kind switch
        {
            MetadataKindEnum.Artist => ArtistFilterID,
            MetadataKindEnum.Album => AlbumFilterID,
            MetadataKindEnum.Genre => GenreFilterID,
            _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(MetadataKindEnum))
        };
    }
}
