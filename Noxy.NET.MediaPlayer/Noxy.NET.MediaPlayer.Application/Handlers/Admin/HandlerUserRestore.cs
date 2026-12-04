using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerUserRestore(IUnitOfWorkFactory factoryUnitOfWork) : ICommandHandler<CommandUserRestore>
{
    public async ValueTask<Unit> Handle(CommandUserRestore command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityUser target = await uow.Authentication.FindUserByID(command.TargetUserID, cancellationToken) ?? throw new UserNotFoundException();

        if (target.State == UserStateEnum.HardRemoved) throw new InvalidRoleOperationException("A hard removed account cannot be restored.");

        // Restoring an account that is active is nothing to do.
        if (target.State == UserStateEnum.SoftRemoved) await uow.Admin.SetUserState(target.ID, UserStateEnum.Active, null, cancellationToken);

        return Unit.Value;
    }
}
