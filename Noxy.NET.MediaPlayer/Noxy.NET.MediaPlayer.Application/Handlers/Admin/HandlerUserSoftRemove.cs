using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerUserSoftRemove(IUnitOfWorkFactory factoryUnitOfWork, IRightsService serviceRights, TimeProvider time) : ICommandHandler<CommandUserSoftRemove>
{
    public async ValueTask<Unit> Handle(CommandUserSoftRemove command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityUser target = await UserRemoval.FindRemovable(uow, serviceRights, command.UserID, command.TargetUserID, cancellationToken);

        // Only an active account is soft removed; one that already is, or is gone, is left as it is.
        if (target.State != UserStateEnum.Active) return Unit.Value;

        DateTime now = time.GetUtcNow().UtcDateTime;
        await uow.Admin.SetUserState(target.ID, UserStateEnum.SoftRemoved, now, cancellationToken);
        await UserRemoval.Shut(uow, target.ID, now, cancellationToken);

        return Unit.Value;
    }
}
