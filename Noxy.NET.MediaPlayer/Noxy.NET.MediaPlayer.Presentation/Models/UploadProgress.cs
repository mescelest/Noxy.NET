namespace Noxy.NET.MediaPlayer.Presentation.Models;

// Where the files that are being uploaded stand. Done counts the files with a final answer (stored, already in the library, or failed), Failed the failed ones among them. WaitingUntil is set while the server has asked the app to slow down and the next file waits for it.
public record UploadProgress(int Total, int Done, int Failed, DateTime? WaitingUntil);
