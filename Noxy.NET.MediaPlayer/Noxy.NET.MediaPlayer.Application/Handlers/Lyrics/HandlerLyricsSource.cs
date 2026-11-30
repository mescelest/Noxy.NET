using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyricsSource(IUnitOfWorkFactory factoryUnitOfWork) : IQueryHandler<QueryLyricsSource, ResponseLyricsSource>
{
    public async ValueTask<ResponseLyricsSource> Handle(QueryLyricsSource query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityLyrics lyrics = await uow.Lyrics.FindLyrics(query.ID, query.UserID, cancellationToken) ?? throw new LyricsNotFoundException();

        return new() { ID = lyrics.ID, Title = lyrics.Title, Artist = lyrics.Artist, Album = lyrics.Album, IsTimed = lyrics.IsTimed, Text = lyrics.Text };
    }
}
