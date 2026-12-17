using Mediator;
using Noxy.NET.MediaPlayer.Application.Models.Metadata;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Queries.Playlist;

public record QueryPlaylistArt(Guid UserID, Guid PlaylistID, string? IfNoneMatch, ArtResolutionEnum Resolution) : IQuery<ArtPicture?>;
