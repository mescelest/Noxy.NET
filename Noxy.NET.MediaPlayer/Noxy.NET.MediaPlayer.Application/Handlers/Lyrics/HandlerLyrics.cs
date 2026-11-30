using Mediator;
using Noxy.NET.MediaPlayer.Application.Extensions;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyrics(IUnitOfWorkFactory factoryUnitOfWork) : IQueryHandler<QueryLyrics, ResponseLyricsDetail>
{
    public async ValueTask<ResponseLyricsDetail> Handle(QueryLyrics query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityLyrics lyrics = await uow.Lyrics.FindLyrics(query.ID, query.UserID, cancellationToken) ?? throw new LyricsNotFoundException();

        return lyrics.ToDetailResponse();
    }
}
