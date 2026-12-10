namespace Noxy.NET.MediaPlayer.Presentation.Models;

// How loud the two songs of a crossfade are, as a share of their own volume, at a point of the fade from 0 (just started) to 1 (done). Equal power: the sum of the squares stays 1, so the fade does not dip in the middle.
public static class CrossfadeCurve
{
    // The longest sleep before a fade, so a seek or a position that drifts is noticed soon.
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    // How long nothing needs doing before the fade of this length starts.
    public static TimeSpan WaitBeforeFade(TimeSpan remaining, TimeSpan length)
    {
        TimeSpan wait = remaining - length;
        if (wait <= TimeSpan.Zero) return TimeSpan.Zero;

        return wait < LongestWait ? wait : LongestWait;
    }

    public static double OutVolume(double progress)
    {
        return Math.Cos(Math.Clamp(progress, 0, 1) * Math.PI / 2);
    }

    public static double InVolume(double progress)
    {
        return Math.Sin(Math.Clamp(progress, 0, 1) * Math.PI / 2);
    }
}
