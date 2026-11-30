namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// One line of lyrics; a null start means the line is not timed.
public record LrcLine(TimeSpan? Start, string Text);
