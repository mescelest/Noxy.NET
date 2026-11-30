using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

public record CommandLyricsDelete(Guid UserID, List<Guid> IDList) : ICommand;
