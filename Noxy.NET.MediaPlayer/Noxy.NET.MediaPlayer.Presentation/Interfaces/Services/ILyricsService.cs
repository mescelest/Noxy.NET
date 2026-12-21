using Noxy.NET.MediaPlayer.Application.Requests.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// The lyrics pages' view of the server. A failure is thrown as the API client throws it (ApiException, HttpRequestException).
public interface ILyricsService
{
    Task<List<ResponseLyrics>> GetList();

    Task<LyricsLineSet> Get(Guid id);

    // One result per file, in order; with replace, lyrics with the same title, album and artist are overwritten instead of refused. No files, no call. The files go to the server in batches (it takes a limited number at once); onProgress is told how many files have an answer, of how many, before the first batch and after each.
    Task<List<ResponseLyricsUpload>> Upload(List<(string FileName, byte[] Content)> fileList, bool replace = false, Action<int, int>? onProgress = null);

    // Makes the songs the exact set coupled to the lyrics, then reads the library again so this device knows which songs have lyrics. A failed read of the library does not fail the call.
    Task<ResponseLyrics> SetSongList(Guid id, List<Guid> mediaFileIDList);

    // The lyrics as they are stored, text included.
    Task<ResponseLyricsSource> GetSource(Guid id);

    // Saves the editor's lyrics. A conflict (ApiException, 409) means other lyrics have the title, album and artist: the caller asks the user, and sends the request again with ReplaceExisting. A save that replaced lyrics reads the library again, since their songs moved.
    Task<ResponseLyrics> Update(Guid id, RequestUpdateLyrics request);

    // The matches of the online lyrics source for the terms (trimmed), synced ones first. No title and no artist, no call. A failure is thrown as the API client throws it; a 503 means the source cannot be reached.
    Task<List<ResponseLyricsLookup>> LookUp(LyricsLookupTerms terms);

    // Stores a match the user picked as lyrics of their own, then reads the library again so this device knows which songs have lyrics. A conflict (ApiException, 409) means other lyrics have the key: the caller asks the user, and sends the request again with Replace.
    Task<ResponseLyrics> Create(RequestCreateLyrics request);

    // What the server allows.
    Task<ResponseLyricsLimits> GetLimits();

    // The songs stay; they only lose the coupling. No IDs, no call.
    Task Delete(List<Guid> idList);
}
