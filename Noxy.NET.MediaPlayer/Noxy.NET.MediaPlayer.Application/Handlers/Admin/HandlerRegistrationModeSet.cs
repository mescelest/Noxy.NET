using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerRegistrationModeSet(IUnitOfWorkFactory factoryUnitOfWork) : ICommandHandler<CommandRegistrationModeSet>
{
    public async ValueTask<Unit> Handle(CommandRegistrationModeSet command, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(command.Mode)) throw new InvalidRoleOperationException("The registration mode is not valid.");

        await using IUnitOfWork uow = factoryUnitOfWork.Create();
        await uow.Admin.SetRegistrationMode(command.Mode, cancellationToken);

        return Unit.Value;
    }
}
