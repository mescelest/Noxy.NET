using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerDefaultRoleSet(IUnitOfWorkFactory factoryUnitOfWork, IRightsService serviceRights) : ICommandHandler<CommandDefaultRoleSet>
{
    public async ValueTask<Unit> Handle(CommandDefaultRoleSet command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        if (command.RoleID is { } roleID)
        {
            EntityRole role = await uow.Admin.FindRole(roleID, cancellationToken) ?? throw new RoleNotFoundException();

            // Everyone who signs up afterwards gets these rights, so it is handing out the role like any other.
            UserRights editor = await serviceRights.Get(command.UserID, cancellationToken);
            if (!editor.Covers(role.Rights)) throw new InvalidRoleOperationException("You can only pick a role whose rights you hold yourself.");
        }

        await uow.Admin.SetDefaultRole(command.RoleID, cancellationToken);

        return Unit.Value;
    }
}
