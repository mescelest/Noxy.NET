using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandUserSoftRemove(Guid UserID, Guid TargetUserID) : ICommand;
