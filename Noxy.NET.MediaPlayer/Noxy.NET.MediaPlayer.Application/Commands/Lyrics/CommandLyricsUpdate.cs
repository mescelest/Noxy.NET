using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

public record CommandLyricsUpdate(Guid UserID, Guid ID, string Title, string? Artist, string? Album, string Text, bool ReplaceExisting) : ICommand<ResponseLyrics>;
