using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Extensions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyricsList(IUnitOfWorkFactory factoryUnitOfWork) : IQueryHandler<QueryLyricsList, List<ResponseLyrics>>
{
    public async ValueTask<List<ResponseLyrics>> Handle(QueryLyricsList query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        List<LyricsSummary> summaryList = await uow.Lyrics.GetLyricsSummaryList(query.UserID, cancellationToken);

        return [.. summaryList.Select(x => x.Lyrics.ToResponse(x.SongCount))];
    }
}
