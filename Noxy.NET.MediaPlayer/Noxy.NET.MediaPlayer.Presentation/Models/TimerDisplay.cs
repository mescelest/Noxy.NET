namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the timer of the player bar shows, and whether it can be pressed to show the other time. In a small window it is only the time left. When the duration is not known there is no time left to show, so it is the time played alone and cannot be pressed.
// The time played is cut to whole seconds and the time left is rounded up, so the two always add up to the total.
public sealed record TimerDisplay(string Text, bool CanToggle, bool ShowsRemaining)
{
    private const string Placeholder = "--:--";

    public static TimerDisplay Of(TimeSpan position, TimeSpan duration, bool showRemaining, bool isCompact)
    {
        // Nothing known yet (nothing is playing, or the song is still loading): a placeholder. A song that plays without a known length still shows how far it is.
        if (duration <= TimeSpan.Zero) return new(Played(position) == TimeSpan.Zero ? Placeholder : Format(Played(position)), false, false);

        string left = "-" + Format(Left(position, duration));
        if (isCompact) return new(left, false, true);

        string total = Format(Played(duration));

        return new(showRemaining ? $"{left} / {total}" : $"{Format(Played(position))} / {total}", true, showRemaining);
    }

    private static TimeSpan Played(TimeSpan time) => TimeSpan.FromSeconds(Math.Max(0, Math.Floor(time.TotalSeconds)));

    private static TimeSpan Left(TimeSpan position, TimeSpan duration) => TimeSpan.FromSeconds(Math.Max(0, Math.Ceiling((duration - position).TotalSeconds)));

    // Minutes and seconds; the minutes are not wrapped at an hour.
    private static string Format(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds:00}";
}
