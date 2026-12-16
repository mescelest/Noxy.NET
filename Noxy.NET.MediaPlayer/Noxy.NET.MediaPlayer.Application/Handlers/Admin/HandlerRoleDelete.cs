using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.Shared.Server.Entities;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerRoleDelete(IUnitOfWorkFactory factoryUnitOfWork) : ICommandHandler<CommandRoleDelete>
{
    public async ValueTask<Unit> Handle(CommandRoleDelete command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityRole role = await uow.Admin.FindRole(command.ID, cancellationToken) ?? throw new RoleNotFoundException();
        EntityUser editor = await uow.Authentication.FindUserByID(command.UserID, cancellationToken) ?? throw new UserNotFoundException();

        if (editor.RoleID == role.ID) throw new InvalidRoleOperationException("You cannot delete the role you hold.");

        // A role that people hold, or that new accounts get, is not deleted from under them.
        EntityServerSetting setting = await uow.Admin.GetServerSetting(cancellationToken);
        if (setting.DefaultRoleID == role.ID || await uow.Admin.CountUsersWithRole(role.ID, cancellationToken) > 0) throw new RoleInUseException();

        await uow.Admin.DeleteRole(role.ID, cancellationToken);

        return Unit.Value;
    }
}
