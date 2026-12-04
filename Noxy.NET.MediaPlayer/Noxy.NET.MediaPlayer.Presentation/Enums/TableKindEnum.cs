namespace Noxy.NET.MediaPlayer.Presentation.Enums;

// The tables whose columns the user can set; each keeps its own layout on this device.
public enum TableKindEnum
{
    // The Library, the playlists, and the pages of an artist, an album and a genre share one layout.
    MediaFiles,
    Queue,

    // Its columns are fixed; only the widths are the user's.
    Organise,

    // The lyrics list: its columns are fixed; only the widths of the artist and the album are the user's.
    Lyrics,

    // The users and the roles of the admin page: their columns are fixed; only the widths of the role, the inviter and the rights are the user's.
    AdminUsers,
    AdminRoles
}
