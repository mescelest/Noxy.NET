using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Queries.Lyrics;

public record QueryLyricsLimits(Guid UserID) : IQuery<ResponseLyricsLimits>;
