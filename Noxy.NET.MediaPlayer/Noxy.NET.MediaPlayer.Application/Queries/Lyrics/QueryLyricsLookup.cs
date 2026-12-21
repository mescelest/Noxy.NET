using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Queries.Lyrics;

public record QueryLyricsLookup(Guid UserID, string? Title, string? Artist, string? Album) : IQuery<List<ResponseLyricsLookup>>;
