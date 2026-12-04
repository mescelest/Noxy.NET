using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

public class ConfigLoudness
{
    public const string SectionName = "Loudness";

    [Required]
    public string FfmpegPath { get; set; } = "ffmpeg";

    [Range(1, 600)]
    public int TimeoutSeconds { get; set; } = 60;
}
