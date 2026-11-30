using Mediator;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyricsLimits(IOptions<ConfigLyrics> configLyrics) : IQueryHandler<QueryLyricsLimits, ResponseLyricsLimits>
{
    public ValueTask<ResponseLyricsLimits> Handle(QueryLyricsLimits query, CancellationToken cancellationToken)
    {
        return ValueTask.FromResult(new ResponseLyricsLimits { MaxLinkedSongs = configLyrics.Value.MaxLinkedSongs });
    }
}
