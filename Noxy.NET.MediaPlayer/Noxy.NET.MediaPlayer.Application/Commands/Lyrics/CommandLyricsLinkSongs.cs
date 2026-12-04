using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

public record CommandLyricsLinkSongs(Guid UserID, Guid ID, List<Guid> MediaFileIDList) : ICommand<ResponseLyrics>;
