using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;

namespace Noxy.NET.MediaPlayer.Application.Commands.Playlist;

// A null picture removes the one the playlist has.
public record CommandPlaylistArtSet(Guid UserID, Guid ID, byte[]? Picture) : ICommand<ResponsePlaylist>;
