using Mediator;
using Noxy.NET.MediaPlayer.Application.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;

namespace Noxy.NET.MediaPlayer.Application.Commands.Playlist;

public record CommandPlaylistUpdate(
    Guid UserID,
    Guid ID,
    Optional<string?> Name = default,
    Optional<bool> AllowDuplicates = default,
    Optional<int?> ArtHue = default
) : ICommand<ResponsePlaylist>;
