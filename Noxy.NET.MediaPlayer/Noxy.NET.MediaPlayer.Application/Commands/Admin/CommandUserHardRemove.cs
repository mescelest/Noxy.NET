using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandUserHardRemove(Guid UserID, Guid TargetUserID) : ICommand;
