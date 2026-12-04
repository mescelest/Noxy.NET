using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandUserRoleSet(Guid UserID, Guid TargetUserID, Guid? RoleID) : ICommand;
