namespace Noxy.NET.MediaPlayer.Presentation.Models;

// One line of the lyrics being edited. The key is what the page tells the line by while it is moved, edited or deleted; the time is none for a line that is only text.
public sealed class LyricsDraftLine(Guid key, TimeSpan? time, string text)
{
    public Guid Key { get; } = key;

    public TimeSpan? Time { get; set; } = time;

    public string Text { get; set; } = text;
}
