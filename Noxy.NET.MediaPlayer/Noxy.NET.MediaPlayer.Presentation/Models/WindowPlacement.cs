using System.Globalization;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// Where the window of the app was and how big, kept on the device for the next start. The size and the position are those of the window when it is not maximised, so that un-maximising goes back to them. X and Y are null when the window has no position to go back to (the default one is used). All in pixels.
public sealed record WindowPlacement(int? X, int? Y, int Width, int Height, bool IsMaximized)
{
    private const char Separator = ';';
    private const int FieldCount = 5;

    // The text kept on the device: x;y;width;height;maximised (1 or 0). A missing position is left empty. Written the same in every culture, so a text kept under one is read under another.
    public string Serialize()
    {
        return string.Join(Separator, X?.ToString(CultureInfo.InvariantCulture), Y?.ToString(CultureInfo.InvariantCulture), Width.ToString(CultureInfo.InvariantCulture), Height.ToString(CultureInfo.InvariantCulture), IsMaximized ? 1 : 0);
    }

    // Null when the text is not a placement (nothing kept, damaged, or a size that is not positive): the window then opens as it does the first time.
    public static WindowPlacement? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        string[] partList = text.Split(Separator);
        if (partList.Length != FieldCount) return null;

        if (!TryParseOptional(partList[0], out int? x) || !TryParseOptional(partList[1], out int? y)) return null;
        if (!int.TryParse(partList[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int width) || width <= 0) return null;
        if (!int.TryParse(partList[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int height) || height <= 0) return null;
        if (partList[4] is not ("0" or "1")) return null;

        return new(x, y, width, height, partList[4] == "1");
    }

    // The placement as it can be used now, with the displays that are connected now: never narrower than the minimum, never bigger than the display it is on, and inside that display (the one it covers most). A window that is on no display any more (it was on one that is gone) keeps its size and loses its position, so it opens where a new window does.
    public WindowPlacement FitTo(IReadOnlyList<ScreenRect> workAreaList, int minimumWidth)
    {
        int width = Math.Max(Width, minimumWidth);
        if (workAreaList.Count == 0 || X is not { } x || Y is not { } y) return this with { Width = width };

        ScreenRect saved = new(x, y, width, Height);
        ScreenRect area = workAreaList.OrderByDescending(item => item.OverlapArea(saved)).First();
        if (area.OverlapArea(saved) == 0) return new(null, null, Math.Min(width, workAreaList[0].Width), Math.Min(Height, workAreaList[0].Height), IsMaximized);

        int fittedWidth = Math.Min(width, area.Width);
        int fittedHeight = Math.Min(Height, area.Height);

        return new(Math.Clamp(x, area.X, area.Right - fittedWidth), Math.Clamp(y, area.Y, area.Bottom - fittedHeight), fittedWidth, fittedHeight, IsMaximized);
    }

    private static bool TryParseOptional(string text, out int? value)
    {
        value = null;
        if (text.Length == 0) return true;

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)) return false;

        value = parsed;

        return true;
    }
}
