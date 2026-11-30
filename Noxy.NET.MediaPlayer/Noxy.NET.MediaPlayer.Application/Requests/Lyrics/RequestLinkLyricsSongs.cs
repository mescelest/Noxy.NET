using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Requests.Lyrics;

public class RequestLinkLyricsSongs
{
    // The songs that are to be coupled to the lyrics, and no others; empty uncouples them all. The server's own limit is applied by the handler, this only keeps the request small.
    [Required]
    [MaxLength(1000)]
    public List<Guid> MediaFileIDList { get; set; } = [];

    public CommandLyricsLinkSongs ToCommand(Guid userID, Guid id)
    {
        return new(userID, id, MediaFileIDList);
    }
}
