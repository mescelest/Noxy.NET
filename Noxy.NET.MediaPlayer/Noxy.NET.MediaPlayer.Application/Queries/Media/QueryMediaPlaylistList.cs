using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;

namespace Noxy.NET.MediaPlayer.Application.Queries.Media;

public record QueryMediaPlaylistList(Guid UserID, Guid ID) : IQuery<List<ResponsePlaylist>>;
