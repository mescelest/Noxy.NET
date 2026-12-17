using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

public class ConfigArt
{
    public const string SectionName = "Art";

    [Range(32, 2048)]
    public int ThumbnailMaxPixels { get; set; } = 1000;

    // The small picture lists and tables show, made from the stored thumbnail the first time it is asked for.
    [Range(32, 2048)]
    public int SmallThumbnailMaxPixels { get; set; } = 192;
}
