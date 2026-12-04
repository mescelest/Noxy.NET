using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

public class ConfigLyrics
{
    public const string SectionName = "Lyrics";

    [Range(1, 1000)]
    public int MaxLinkedSongs { get; set; } = 100;
}
