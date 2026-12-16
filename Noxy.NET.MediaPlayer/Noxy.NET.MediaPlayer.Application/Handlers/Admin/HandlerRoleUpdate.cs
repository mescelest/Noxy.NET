using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.Shared.Server.Entities;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerRoleUpdate(IUnitOfWorkFactory factoryUnitOfWork, IRightsService serviceRights) : ICommandHandler<CommandRoleUpdate, ResponseRole>
{
    public async ValueTask<ResponseRole> Handle(CommandRoleUpdate command, CancellationToken cancellationToken)
    {
        string name = RoleRules.CleanName(command.Name);

        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityRole role = await uow.Admin.FindRole(command.ID, cancellationToken) ?? throw new RoleNotFoundException();
        EntityUser editorUser = await uow.Authentication.FindUserByID(command.UserID, cancellationToken) ?? throw new UserNotFoundException();

        // Nobody edits the role they hold, or they could give themselves more.
        if (editorUser.RoleID == role.ID) throw new InvalidRoleOperationException("You cannot edit the role you hold.");

        // Nor a role that holds rights they lack: they could take away what they are not trusted with.
        UserRights editor = await serviceRights.Get(command.UserID, cancellationToken);
        if (!editor.Covers(role.Rights)) throw new InvalidRoleOperationException("You cannot edit a role that holds rights you lack.");

        RightEnum rights = await RoleRules.CheckRights(serviceRights, command.UserID, command.Rights, cancellationToken);

        if (await uow.Admin.RoleNameExists(name, role.ID, cancellationToken)) throw new RoleNameInUseException();

        role.Name = name;
        role.Rights = rights;
        if (!await uow.Admin.TryUpdateRole(role, cancellationToken)) throw new RoleNotFoundException();

        return new() { ID = role.ID, Name = role.Name, Rights = (int)role.Rights, UserCount = await uow.Admin.CountUsersWithRole(role.ID, cancellationToken) };
    }
}
