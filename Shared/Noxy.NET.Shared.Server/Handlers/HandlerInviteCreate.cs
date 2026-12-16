using Mediator;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Shared.Server.Handlers;

public class HandlerInviteCreate(IAccountUnitOfWorkFactory factoryUnitOfWork, IInviteCodeService serviceInviteCode, IOptionsMonitor<ConfigRegistration> configRegistration, TimeProvider time) : ICommandHandler<CommandInviteCreate, ResponseInviteCreated>
{
    public async ValueTask<ResponseInviteCreated> Handle(CommandInviteCreate command, CancellationToken cancellationToken)
    {
        // Only the choices the server allows: the app asks the server for them.
        if (!configRegistration.CurrentValue.IsInviteExpiryAllowed(command.ExpiryMinutes)) throw new InvalidInviteExpiryException();

        string code = serviceInviteCode.NewCode();
        EntityInvite invite = new()
        {
            EmailBound = command.Email.Trim().ToLowerInvariant(),
            CodeHash = serviceInviteCode.Hash(code),
            CreatedByUserID = command.UserID,
            TimeExpires = time.GetUtcNow().UtcDateTime.AddMinutes(command.ExpiryMinutes)
        };

        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();
        uow.Invites.AddInvite(invite);
        await uow.Commit(cancellationToken);

        return new() { ID = invite.ID, Code = code, TimeExpires = invite.TimeExpires };
    }
}
