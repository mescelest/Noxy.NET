using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerUserRoleSet(IUnitOfWorkFactory factoryUnitOfWork, IRightsService serviceRights) : ICommandHandler<CommandUserRoleSet>
{
    public async ValueTask<Unit> Handle(CommandUserRoleSet command, CancellationToken cancellationToken)
    {
        if (command.UserID == command.TargetUserID) throw new InvalidRoleOperationException("You cannot change your own role.");

        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        _ = await uow.Authentication.FindUserByID(command.TargetUserID, cancellationToken) ?? throw new UserNotFoundException();

        if (command.RoleID is { } roleID)
        {
            EntityRole role = await uow.Admin.FindRole(roleID, cancellationToken) ?? throw new RoleNotFoundException();

            // Only a role whose rights are all within your own can be handed out.
            UserRights editor = await serviceRights.Get(command.UserID, cancellationToken);
            if (!editor.Covers(role.Rights)) throw new InvalidRoleOperationException("You can only assign a role whose rights you hold yourself.");
        }

        await uow.Admin.SetUserRole(command.TargetUserID, command.RoleID, cancellationToken);

        return Unit.Value;
    }
}
