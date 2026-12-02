using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Finds songs, artists, albums and playlists by name in the state the app already holds. It makes no server call.
public interface ISearchService
{
    // A blank query returns nothing. The limit cuts each group; null returns every hit.
    SearchResult Search(string? query, int? limitPerGroup);
}
