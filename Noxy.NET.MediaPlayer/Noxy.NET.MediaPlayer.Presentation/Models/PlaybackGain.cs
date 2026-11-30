namespace Noxy.NET.MediaPlayer.Presentation.Models;

// How much a file is turned up or down so that it plays at the loudness the user aims for. A file that was not measured plays as it is.
public sealed record PlaybackGain
{
    private readonly double _factor = 1;

    private PlaybackGain() { }

    private PlaybackGain(double factor)
    {
        _factor = factor;
    }

    public static PlaybackGain None { get; } = new();

    // The file's loudness and the loudness to aim for, both in LUFS. A boost is only as large as the volume leaves room for: Apply never goes past full volume.
    public static PlaybackGain From(double? loudnessLufs, int targetLufs)
    {
        if (loudnessLufs is not { } loudness || !double.IsFinite(loudness)) return None;

        return new(Math.Pow(10, (targetLufs - loudness) / 20));
    }

    public double Apply(double userVolume)
    {
        return Math.Clamp(userVolume * _factor, 0, 1);
    }
}
