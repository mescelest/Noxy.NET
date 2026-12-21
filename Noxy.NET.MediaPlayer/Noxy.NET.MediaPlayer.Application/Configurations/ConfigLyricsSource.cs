using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

// Lyrics lookup from LRCLIB (lrclib.net).
public class ConfigLyricsSource
{
    public const string SectionName = "LyricsSource";

    [Url]
    public string BaseUrl { get; set; } = "https://lrclib.net/api/";

    // An email address or a URL that LRCLIB can reach the server's owner at. Optional: when set it is added to the User-Agent.
    [MaxLength(200)]
    public string Contact { get; set; } = string.Empty;

    // The most matches one search gives back.
    [Range(1, 50)]
    public int MaxCount { get; set; } = 20;

    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 10;
}
