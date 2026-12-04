using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerInviteRevoke(IUnitOfWorkFactory factoryUnitOfWork, TimeProvider time) : ICommandHandler<CommandInviteRevoke>
{
    public async ValueTask<Unit> Handle(CommandInviteRevoke command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        _ = await uow.Admin.FindInvite(command.ID, cancellationToken) ?? throw new InviteNotFoundException();

        // Only a waiting invite can be revoked. One that is already used, expired or revoked is left as it is, so asking twice is not an error.
        await uow.Admin.TryRevokeInvite(command.ID, time.GetUtcNow().UtcDateTime, cancellationToken);

        return Unit.Value;
    }
}
