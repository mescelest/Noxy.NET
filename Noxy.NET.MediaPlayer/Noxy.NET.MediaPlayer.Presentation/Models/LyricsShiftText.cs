using System.Globalization;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What was typed in the box for moving times: seconds, signed, with a decimal point or comma. Never changes.
public readonly record struct LyricsShiftText(string Text)
{
    // The most that can be moved, in seconds: the longest time a line can have is a little under this.
    private const double MaxSeconds = 6000;

    // The move that was typed; false when the text is no number or is out of range.
    public bool TryGetDelta(out TimeSpan delta)
    {
        bool isNumber = double.TryParse((Text ?? string.Empty).Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds);
        bool isValid = isNumber && double.IsFinite(seconds) && Math.Abs(seconds) <= MaxSeconds;
        delta = isValid ? TimeSpan.FromSeconds(seconds) : TimeSpan.Zero;

        return isValid;
    }
}
