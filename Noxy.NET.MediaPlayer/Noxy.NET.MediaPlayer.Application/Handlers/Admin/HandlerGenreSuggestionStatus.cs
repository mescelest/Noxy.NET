using Mediator;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerGenreSuggestionStatus(IUnitOfWorkFactory factoryUnitOfWork, IOptions<ConfigGenreSource> configGenreSource) : IQueryHandler<QueryGenreSuggestionStatus, ResponseGenreSuggestionStatus>
{
    public async ValueTask<ResponseGenreSuggestionStatus> Handle(QueryGenreSuggestionStatus query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();
        bool isAvailable = configGenreSource.Value.IsAvailable;

        return new() { IsAvailable = isAvailable, IsEnabled = isAvailable && (await uow.Admin.GetServerSetting(cancellationToken)).GenreSuggestionsEnabled };
    }
}
