using System.ComponentModel;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// One search hit. The detail is the second line: the artist of a song, the artist names of an album, null for an artist or a playlist.
// AlbumID is the album whose picture stands for the item: a song's album, or the album itself. Artists and playlists have none.
public sealed record SearchItem(SearchItemKindEnum Kind, Guid ID, string Name, string? Detail, Guid? AlbumID = null)
{
    private const string PlaylistRoutePrefix = "playlist/";
    private const string SongRoutePrefix = "song/";

    // The page of the item, relative to the base.
    public string Route => Kind switch
    {
        SearchItemKindEnum.Artist => MetadataKindEnum.Artist.ToRoute(ID),
        SearchItemKindEnum.Album => MetadataKindEnum.Album.ToRoute(ID),
        SearchItemKindEnum.Playlist => $"{PlaylistRoutePrefix}{ID}",
        SearchItemKindEnum.Song => $"{SongRoutePrefix}{ID}",
        _ => throw new InvalidEnumArgumentException(nameof(Kind), (int)Kind, typeof(SearchItemKindEnum))
    };
}
