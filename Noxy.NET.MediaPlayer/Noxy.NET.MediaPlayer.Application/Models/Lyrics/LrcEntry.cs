namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// One line as the parser finds it, before any sorting: the time it sorts by, and the time it shows (null when the line is not stamped).
internal readonly record struct LrcEntry(TimeSpan SortKey, TimeSpan? Start, string Text);
