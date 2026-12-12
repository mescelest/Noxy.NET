using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Interfaces;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerGenreSuggestionSet(IUnitOfWorkFactory factoryUnitOfWork) : ICommandHandler<CommandGenreSuggestionSet>
{
    public async ValueTask<Unit> Handle(CommandGenreSuggestionSet command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();
        await uow.Admin.SetGenreSuggestionsEnabled(command.IsEnabled, cancellationToken);

        return Unit.Value;
    }
}
