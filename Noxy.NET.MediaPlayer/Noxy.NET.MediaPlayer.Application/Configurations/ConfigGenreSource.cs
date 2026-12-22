using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

// Genre suggestions from MusicBrainz.
public class ConfigGenreSource
{
    public const string SectionName = "GenreSource";

    // An email address or a URL that MusicBrainz can reach the server's owner at; it requires one. Empty turns the whole feature off.
    [MaxLength(200)]
    public string Contact { get; set; } = string.Empty;

    [Url]
    public string BaseUrl { get; set; } = "https://musicbrainz.org/ws/2/";

    [Range(0, 100)]
    public int MinimumScore { get; set; } = 90;

    [Range(1, 50)]
    public int MaxCount { get; set; } = 8;

    [Range(0, 720)]
    public int CacheHours { get; set; } = 24;

    // MusicBrainz allows one request a second.
    [Range(0, 60000)]
    public int RequestSpacingMilliseconds { get; set; } = 1000;

    // How long to wait before asking a busy source again; the second wait is twice this.
    [Range(0, 60000)]
    public int RetryDelayMilliseconds { get; set; } = 2000;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(Contact);
}
