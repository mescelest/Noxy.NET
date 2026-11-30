using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

// Makes the list exactly the songs coupled to the lyrics.
public record CommandLyricsLinkSongs(Guid UserID, Guid ID, List<Guid> MediaFileIDList) : ICommand<ResponseLyrics>;
