using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Queries.Lyrics;

public record QueryLyricsList(Guid UserID) : IQuery<List<ResponseLyrics>>;
