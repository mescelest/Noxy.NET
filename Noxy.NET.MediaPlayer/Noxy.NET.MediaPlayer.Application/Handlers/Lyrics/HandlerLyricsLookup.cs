using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyricsLookup(ILyricsSourceService serviceLyricsSource) : IQueryHandler<QueryLyricsLookup, List<ResponseLyricsLookup>>
{
    public async ValueTask<List<ResponseLyricsLookup>> Handle(QueryLyricsLookup query, CancellationToken cancellationToken)
    {
        // The lookup can take seconds, so no unit of work is held while it runs.
        return await serviceLyricsSource.Search(query.Title, query.Artist, query.Album, cancellationToken) ?? throw new LyricsSourceUnavailableException();
    }
}
