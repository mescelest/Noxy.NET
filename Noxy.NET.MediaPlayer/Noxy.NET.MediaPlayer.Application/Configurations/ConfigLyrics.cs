using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

public class ConfigLyrics
{
    public const string SectionName = "Lyrics";

    // The most songs that can be coupled to one set of lyrics by hand. Coupling by title, album and artist when a song is uploaded is not limited by it.
    [Range(1, 1000)]
    public int MaxLinkedSongs { get; set; } = 100;
}
