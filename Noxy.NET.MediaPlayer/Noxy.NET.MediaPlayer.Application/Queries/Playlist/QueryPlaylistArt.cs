using Mediator;
using Noxy.NET.MediaPlayer.Application.Models.Metadata;

namespace Noxy.NET.MediaPlayer.Application.Queries.Playlist;

public record QueryPlaylistArt(Guid UserID, Guid PlaylistID, string? IfNoneMatch) : IQuery<ArtPicture?>;
