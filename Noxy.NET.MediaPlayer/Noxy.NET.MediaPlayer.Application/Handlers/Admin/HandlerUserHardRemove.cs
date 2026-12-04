using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerUserHardRemove(IUnitOfWorkFactory factoryUnitOfWork, IRightsService serviceRights, IUserDataRemovalService serviceDataRemoval, TimeProvider time) : ICommandHandler<CommandUserHardRemove>
{
    public async ValueTask<Unit> Handle(CommandUserHardRemove command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityUser target = await UserRemoval.FindRemovable(uow, serviceRights, command.UserID, command.TargetUserID, cancellationToken);

        if (target.State == UserStateEnum.HardRemoved) return Unit.Value;

        DateTime now = time.GetUtcNow().UtcDateTime;

        // Shut first, so that when the deletion stops halfway the account is already out of use and a repeat finishes the job.
        if (target.State == UserStateEnum.Active) await uow.Admin.SetUserState(target.ID, UserStateEnum.SoftRemoved, now, cancellationToken);
        await UserRemoval.Shut(uow, target.ID, now, cancellationToken);

        await serviceDataRemoval.Remove(target.ID, cancellationToken);
        await uow.Admin.MarkUserHardRemoved(target.ID, now, cancellationToken);

        return Unit.Value;
    }
}
