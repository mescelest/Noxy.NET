using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Declarations;

namespace Noxy.NET.MediaPlayer.Application.Requests.Lyrics;

public class RequestCreateLyrics
{
    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Artist { get; set; }

    [MaxLength(255)]
    public string? Album { get; set; }

    // The whole text, headers included: LRC text when it is timed, else plain text.
    [MaxLength(LyricsLimit.MaxTextLength)]
    public string Text { get; set; } = string.Empty;

    // A song of the user to couple to the lyrics, besides the songs whose title, album and first artist make the key of the lyrics.
    public Guid? MediaFileID { get; set; }

    // Lyrics of the user that have the key these make are overwritten by this text, and keep their songs. Without it such a request is refused with a conflict.
    public bool Replace { get; set; }

    public CommandLyricsCreate ToCommand(Guid userID)
    {
        return new(userID, Title, Artist, Album, Text, MediaFileID, Replace);
    }
}
