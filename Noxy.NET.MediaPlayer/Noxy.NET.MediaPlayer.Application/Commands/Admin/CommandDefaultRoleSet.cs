using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandDefaultRoleSet(Guid UserID, Guid? RoleID) : ICommand;
