namespace Noxy.NET.MediaPlayer.Presentation.Enums;

public enum MediaFileTableColumnEnum
{
    Select,
    State,
    Title,
    Artist,
    Album,
    Genre,
    Duration,
    Year,
    Added,

    // The columns of the admin tables. They are not offered for the library: only the admin tables show them.
    Role,
    InvitedBy,
    Rights
}
