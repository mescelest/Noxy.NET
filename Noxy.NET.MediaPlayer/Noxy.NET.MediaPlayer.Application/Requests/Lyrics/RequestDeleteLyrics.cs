using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Requests.Lyrics;

public class RequestDeleteLyrics
{
    [Required]
    [MinLength(1)]
    [MaxLength(1000)]
    public List<Guid> IDList { get; set; } = [];

    public CommandLyricsDelete ToCommand(Guid userID)
    {
        return new(userID, IDList);
    }
}
