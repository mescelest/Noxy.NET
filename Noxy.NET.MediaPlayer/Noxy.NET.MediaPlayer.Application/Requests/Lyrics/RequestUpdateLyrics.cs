using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Declarations;

namespace Noxy.NET.MediaPlayer.Application.Requests.Lyrics;

public class RequestUpdateLyrics
{
    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Artist { get; set; }

    [MaxLength(255)]
    public string? Album { get; set; }

    // The whole text, headers included; may be empty (lyrics that are still to be written).
    [MaxLength(LyricsLimit.MaxTextLength)]
    public string Text { get; set; } = string.Empty;

    // Other lyrics of the user that have the title, album and artist this gives are replaced by these, and their songs are coupled to these. Without it such a save is refused with a conflict.
    public bool ReplaceExisting { get; set; }

    public CommandLyricsUpdate ToCommand(Guid userID, Guid id)
    {
        return new(userID, id, Title, Artist, Album, Text, ReplaceExisting);
    }
}
