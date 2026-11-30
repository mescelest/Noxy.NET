using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Takes songs and lyrics out of the library as files, named by the user's pattern (ExportName). One item is one file with a save dialog of its own; several are one zip (one save dialog) with every item in it, in the folders the pattern makes. Both need the server, so offline nothing is done and the result says why. A cancelled save dialog or a stopped export is no failure: nothing is saved and nothing is reported. An item that fails is skipped, counted in the result, and the rest go on.
public interface IExportService
{
    // The songs as the server hands them out, with their tags written (the tagged download).
    Task<BulkResult> ExportSongList(List<Guid> mediaFileIDList, IExportProgress? progress = null);

    // Each set of lyrics as .lrc (timed, with title, artist and album headers added when it has none) or .txt (plain).
    Task<BulkResult> ExportLyricsList(List<Guid> lyricsIDList, IExportProgress? progress = null);
}
