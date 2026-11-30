namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// One header line of an LRC file, such as [ti:Title]: the name in lower case and the value trimmed.
public record LrcHeader(string Name, string Value);
