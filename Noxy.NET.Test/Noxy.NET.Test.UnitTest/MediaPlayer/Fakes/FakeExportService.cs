using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeExportService : IExportService
{
    // The lists of every call, in order.
    public List<List<Guid>> SongCallList { get; } = [];

    public List<List<Guid>> LyricsCallList { get; } = [];

    // What the calls answer.
    public BulkResult SongResult { get; set; } = new(0, [], null);

    public BulkResult LyricsResult { get; set; } = new(0, [], null);

    public Task<BulkResult> ExportSongList(List<Guid> mediaFileIDList, IExportProgress? progress = null)
    {
        SongCallList.Add(mediaFileIDList);
        return Task.FromResult(SongResult);
    }

    public Task<BulkResult> ExportLyricsList(List<Guid> lyricsIDList, IExportProgress? progress = null)
    {
        LyricsCallList.Add(lyricsIDList);
        return Task.FromResult(LyricsResult);
    }
}
