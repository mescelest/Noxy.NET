using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Queries.Media;

public record QueryGenreSuggestionList(Guid UserID, Guid MediaFileID) : IQuery<List<string>>;
