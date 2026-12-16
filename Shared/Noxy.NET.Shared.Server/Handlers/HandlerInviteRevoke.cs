using Mediator;

namespace Noxy.NET.Shared.Server.Handlers;

public class HandlerInviteRevoke(IAccountUnitOfWorkFactory factoryUnitOfWork, TimeProvider time) : ICommandHandler<CommandInviteRevoke>
{
    public async ValueTask<Unit> Handle(CommandInviteRevoke command, CancellationToken cancellationToken)
    {
        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();

        _ = await uow.Invites.FindInvite(command.ID, cancellationToken) ?? throw new InviteNotFoundException();

        // Only a waiting invite can be revoked. One that is already used, expired or revoked is left as it is, so asking twice is not an error.
        await uow.Invites.TryRevokeInvite(command.ID, time.GetUtcNow().UtcDateTime, cancellationToken);

        return Unit.Value;
    }
}
