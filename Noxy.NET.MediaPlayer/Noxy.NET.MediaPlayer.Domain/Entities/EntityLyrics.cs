using Noxy.NET.MediaPlayer.Domain.Abstractions.Entities;

namespace Noxy.NET.MediaPlayer.Domain.Entities;

// A set of lyrics that belongs to the user, not to a song: deleting the songs coupled to it leaves it alone.
public class EntityLyrics : BaseEntity
{
    public required Guid UserID { get; set; }

    public required string Title { get; set; }
    public string? Artist { get; set; }
    public string? Album { get; set; }

    // Title, album and first artist keyed (LyricsKey): a song with the same key is coupled to these lyrics when it is uploaded. Unique per user.
    public required string MatchKey { get; set; }

    // The text as it was uploaded or read: LRC text when it is timed, else plain text.
    public required string Text { get; set; }

    public bool IsTimed { get; set; }

    public DateTime TimeModified { get; set; } = DateTime.UtcNow;
}
