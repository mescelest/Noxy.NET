using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandRoleDelete(Guid UserID, Guid ID) : ICommand;
