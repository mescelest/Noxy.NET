using Mediator;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerInviteCreate(IUnitOfWorkFactory factoryUnitOfWork, IInviteCodeService serviceInviteCode, IOptionsMonitor<ConfigRegistration> configRegistration, TimeProvider time) : ICommandHandler<CommandInviteCreate, ResponseInviteCreated>
{
    public async ValueTask<ResponseInviteCreated> Handle(CommandInviteCreate command, CancellationToken cancellationToken)
    {
        // Only the choices the server allows: the app asks the server for them.
        if (!configRegistration.CurrentValue.InviteExpiryMinutesList.Contains(command.ExpiryMinutes)) throw new InvalidInviteExpiryException();

        string code = serviceInviteCode.NewCode();
        EntityInvite invite = new()
        {
            EmailBound = command.Email.Trim().ToLowerInvariant(),
            CodeHash = serviceInviteCode.Hash(code),
            CreatedByUserID = command.UserID,
            TimeExpires = time.GetUtcNow().UtcDateTime.AddMinutes(command.ExpiryMinutes)
        };

        await using IUnitOfWork uow = factoryUnitOfWork.Create();
        uow.Admin.AddInvite(invite);
        await uow.Commit(cancellationToken);

        return new() { ID = invite.ID, Code = code, TimeExpires = invite.TimeExpires };
    }
}
