using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Queries.Lyrics;

public record QueryLyricsSource(Guid UserID, Guid ID) : IQuery<ResponseLyricsSource>;
