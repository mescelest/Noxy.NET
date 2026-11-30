namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// One uploaded lyrics file: its name and its text, already decoded.
public record LyricsUploadFile(string FileName, string Text);
