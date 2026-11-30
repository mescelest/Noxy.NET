namespace Noxy.NET.MediaPlayer.Presentation.Models;

// A rectangle on the screens, in pixels: the work area of a display (the screen without the taskbar), or where a window sits. A display to the left of or above the main one has negative coordinates.
public readonly record struct ScreenRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;

    // How many pixels the two rectangles have in common; 0 when they do not touch.
    public long OverlapArea(ScreenRect other)
    {
        long width = Math.Min(Right, other.Right) - Math.Max(X, other.X);
        long height = Math.Min(Bottom, other.Bottom) - Math.Max(Y, other.Y);

        return width > 0 && height > 0 ? width * height : 0;
    }
}
