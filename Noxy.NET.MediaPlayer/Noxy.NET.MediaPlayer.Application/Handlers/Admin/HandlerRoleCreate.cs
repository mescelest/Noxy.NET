using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerRoleCreate(IUnitOfWorkFactory factoryUnitOfWork, IRightsService serviceRights) : ICommandHandler<CommandRoleCreate, ResponseRole>
{
    public async ValueTask<ResponseRole> Handle(CommandRoleCreate command, CancellationToken cancellationToken)
    {
        string name = RoleRules.CleanName(command.Name);
        RightEnum rights = await RoleRules.CheckRights(serviceRights, command.UserID, command.Rights, cancellationToken);

        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        if (await uow.Admin.RoleNameExists(name, null, cancellationToken)) throw new RoleNameInUseException();

        EntityRole role = new() { Name = name, Rights = rights };
        uow.Admin.AddRole(role);
        await uow.Commit(cancellationToken);

        return new() { ID = role.ID, Name = role.Name, Rights = (int)role.Rights, UserCount = 0 };
    }
}
