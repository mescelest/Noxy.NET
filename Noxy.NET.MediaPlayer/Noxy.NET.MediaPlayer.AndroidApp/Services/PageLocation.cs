using Noxy.NET.MediaPlayer.AndroidApp.Resources;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The page at an address, as the header and the navigation see it. The path is relative to the base.
public record PageLocation(string Path)
{
    private string Segment => Path.Split('/', '?', '#')[0];

    // A page reached from another one: it has a way back instead of the menu.
    public bool IsDrilled => Segment is "album" or "artist" or "genre" or "playlist" or "song" || IsLyricsEdit;

    public bool IsSong => Segment is "song";

    // The page of an artist, an album or a genre.
    public bool IsMetadata => Segment is "artist" or "album" or "genre";

    public bool IsLyrics => Segment is "lyrics";

    // The editor of one set of lyrics, as against the overview of them all.
    public bool IsLyricsEdit => Segment is "lyrics-editor" && Path.Split('/', '?', '#') is [_, { Length: > 0 }, ..];

    public bool IsLibrary => Segment is "songs";

    public bool IsPlaylistList => Segment is "playlists";

    public bool IsQueue => Segment is "queue";

    public bool IsAdmin => Segment is "admin";
    public bool IsOrganiser => Segment is "organiser";

    // The tab of the organiser the address names; the artists when it names none.
    public MetadataKindEnum OrganiserKind => IsOrganiser && Path.Split('/', '?', '#') is [_, var name, ..]
        ? name switch
        {
            "album" => MetadataKindEnum.Album,
            "genre" => MetadataKindEnum.Genre,
            _ => MetadataKindEnum.Artist
        }
        : MetadataKindEnum.Artist;

    public bool IsInvites => Segment is "invites";

    // The part of the address that names the tab of the administration; none on its first page.
    public string? AdminTab => IsAdmin && Path.Split('/', '?', '#') is [_, { Length: > 0 } tab, ..] ? tab : null;

    // The queue or a playlist in its mode for removing and reordering.
    public bool IsSelecting => (IsQueue || PlaylistID is not null || IsLyricsEdit) && Path.Contains("select=true", StringComparison.OrdinalIgnoreCase);

    // The playlist whose page this is.
    public Guid? PlaylistID => Segment is "playlist" && Path.Split('/', '?', '#') is [_, var id, ..] && Guid.TryParse(id, out Guid parsed) ? parsed : null;

    public string Title => Segment switch
    {
        "" => AndroidTexts.HomeTitle,
        "songs" => AndroidTexts.LibraryTitle,
        "playlists" => AndroidTexts.LibraryTabPlaylists,
        "queue" => AndroidTexts.QueueTitle,
        "search" => AndroidTexts.NavSearch,
        "lyrics" => AndroidTexts.LyricsTitle,
        "lyrics-editor" => IsLyricsEdit ? AndroidTexts.LyricsEditorTitle : AndroidTexts.LyricsTitle,
        "organiser" => AndroidTexts.MetadataBrowseTitle,
        "invites" => AndroidTexts.InvitesTitle,
        "admin" => AndroidTexts.AdminTitle,
        "settings" => AndroidTexts.SettingsTitle,
        "album" => AndroidTexts.AlbumTitle,
        "artist" => AndroidTexts.ArtistTitle,
        "genre" => AndroidTexts.GenreTitle,
        "playlist" => AndroidTexts.PlaylistTitle,
        "song" => AndroidTexts.SongTitle,
        _ => AndroidTexts.NotFoundTitle
    };
}
