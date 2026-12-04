using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandUserRestore(Guid TargetUserID) : ICommand;
