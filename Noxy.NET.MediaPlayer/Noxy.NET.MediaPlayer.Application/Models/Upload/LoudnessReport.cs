using System.Globalization;
using System.Text.RegularExpressions;

namespace Noxy.NET.MediaPlayer.Application.Models.Upload;

// What ffmpeg's ebur128 filter prints when it has gone through a file: the integrated loudness is on the "I:" line of the summary at the end.
public static partial class LoudnessReport
{
    // At or below this the measurement is the filter's floor for silence, not a loudness.
    private const double Floor = -70;

    private const string SummaryMarker = "Summary:";

    [GeneratedRegex(@"^\s*I:\s*(?<value>-?inf|-?\d+(\.\d+)?)\s*LUFS", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex IntegratedLine();

    public static double? Parse(string text)
    {
        int summary = text.LastIndexOf(SummaryMarker, StringComparison.Ordinal);
        if (summary < 0) return null;

        Match match = IntegratedLine().Match(text, summary);
        if (!match.Success) return null;

        if (!double.TryParse(match.Groups["value"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || !double.IsFinite(value) || value <= Floor) return null;

        return value;
    }
}
