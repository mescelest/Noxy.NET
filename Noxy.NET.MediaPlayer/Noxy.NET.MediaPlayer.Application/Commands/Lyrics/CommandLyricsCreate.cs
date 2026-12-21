using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

public record CommandLyricsCreate(Guid UserID, string Title, string? Artist, string? Album, string Text, Guid? MediaFileID, bool Replace) : ICommand<ResponseLyrics>;
