using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

public class ConfigLoudness
{
    public const string SectionName = "Loudness";

    // The ffmpeg program that measures the loudness of an uploaded file: a name found on the path, or a full path.
    [Required]
    public string FfmpegPath { get; set; } = "ffmpeg";

    // How long one measurement may take before it is given up on and the file is left without a loudness.
    [Range(1, 600)]
    public int TimeoutSeconds { get; set; } = 60;
}
