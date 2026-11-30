using System.Globalization;
using System.Text.RegularExpressions;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The time of a line of lyrics as the editor shows and takes it: mm:ss.xx, from 00:00.00 to 99:59.99, in hundredths of a second (the precision of an LRC file).
public static partial class LyricsTime
{
    private const long HundredthTicks = TimeSpan.TicksPerMillisecond * 10;
    private const long MaxHundredths = 99 * 6000 + 59 * 100 + 99;

    public static TimeSpan Max => TimeSpan.FromTicks(MaxHundredths * HundredthTicks);

    public static string Format(TimeSpan time) => LrcDocument.FormatStamp(time);

    // m:ss, mm:ss, with a fraction of one to three digits (a dot or a comma), or seconds alone. ASCII digits only, seconds below 60. More than three digits of fraction, a sign or any other character is refused; the time is then zero.
    public static bool TryParse(string? text, out TimeSpan time)
    {
        time = TimeSpan.Zero;

        if (text is null || TimeRegex().Match(text.Trim()) is not { Success: true } match) return false;

        int minutes = match.Groups[1].Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        int seconds = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        if (seconds > 59) return false;

        double fraction = match.Groups[3].Success ? double.Parse($"0.{match.Groups[3].Value}", CultureInfo.InvariantCulture) : 0;
        TimeSpan parsed = TimeSpan.FromSeconds(minutes * 60.0 + seconds + fraction);
        if (Round(parsed) > Max) return false;

        time = Round(parsed);
        return true;
    }

    // The time moved by the delta (no time counts as zero), held between zero and the maximum, in hundredths.
    public static TimeSpan Step(TimeSpan? current, TimeSpan delta)
    {
        TimeSpan moved = Round((current ?? TimeSpan.Zero) + delta);

        return moved > Max ? Max : moved;
    }

    // To hundredths of a second, never below zero.
    public static TimeSpan Round(TimeSpan time)
    {
        long hundredths = (long)Math.Round(time.Ticks / (double)HundredthTicks, MidpointRounding.AwayFromZero);

        return TimeSpan.FromTicks(Math.Max(0, hundredths) * HundredthTicks);
    }

    [GeneratedRegex(@"^(?:([0-9]{1,2}):)?([0-9]{1,2})(?:[.,]([0-9]{1,3}))?$")]
    private static partial Regex TimeRegex();
}
