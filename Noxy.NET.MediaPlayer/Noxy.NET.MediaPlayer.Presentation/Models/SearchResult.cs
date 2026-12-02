namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The hits of one search, in a list per kind, each in rank order.
public sealed record SearchResult(List<SearchItem> SongList, List<SearchItem> ArtistList, List<SearchItem> AlbumList, List<SearchItem> PlaylistList)
{
    public static SearchResult Empty => new([], [], [], []);

    public bool IsEmpty => All.Count == 0;

    // Songs, artists, albums and playlists, in that order: the order the box shows and moves through.
    public List<SearchItem> All => [.. SongList, .. ArtistList, .. AlbumList, .. PlaylistList];
}
