using Noxy.NET.MediaPlayer.Application.Requests.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class LyricsService(IApiClient clientApi, ISyncService serviceSync) : ILyricsService
{
    // The server takes up to 50 files in a request; fewer keeps a request short, so the progress moves.
    private const int UploadBatchSize = 10;

    public async Task<List<ResponseLyrics>> GetList()
    {
        return await clientApi.GetLyricsList();
    }

    public async Task<LyricsLineSet> Get(Guid id)
    {
        return new(await clientApi.GetLyrics(id));
    }

    public async Task<List<ResponseLyricsUpload>> Upload(List<(string FileName, byte[] Content)> fileList, bool replace = false, Action<int, int>? onProgress = null)
    {
        if (fileList.Count == 0) return [];

        List<ResponseLyricsUpload> resultList = [];
        onProgress?.Invoke(0, fileList.Count);
        foreach ((string FileName, byte[] Content)[] batch in fileList.Chunk(UploadBatchSize))
        {
            resultList.AddRange(await clientApi.UploadLyrics([.. batch], replace));
            onProgress?.Invoke(resultList.Count, fileList.Count);
        }

        // Lyrics that were stored may have been coupled to songs, and this device learns which song has lyrics from its copy of the library.
        if (resultList.Any(x => x.Outcome == LyricsUploadOutcomeEnum.Created)) await ReadLibraryAgain();

        return resultList;
    }

    public async Task<ResponseLyrics> SetSongList(Guid id, List<Guid> mediaFileIDList)
    {
        ResponseLyrics lyrics = await clientApi.SetLyricsSongList(id, mediaFileIDList);
        await ReadLibraryAgain();

        return lyrics;
    }

    public async Task<ResponseLyricsSource> GetSource(Guid id)
    {
        return await clientApi.GetLyricsSource(id);
    }

    public async Task<ResponseLyrics> Update(Guid id, RequestUpdateLyrics request)
    {
        ResponseLyrics lyrics = await clientApi.UpdateLyrics(id, request);
        if (request.ReplaceExisting) await ReadLibraryAgain();

        return lyrics;
    }

    public async Task<List<ResponseLyricsLookup>> LookUp(LyricsLookupTerms terms)
    {
        LyricsLookupTerms trimmed = terms.Trimmed();
        if (trimmed.IsEmpty) return [];

        return await clientApi.LookUpLyrics(trimmed.Title, trimmed.Artist, trimmed.Album);
    }

    public async Task<ResponseLyrics> Create(RequestCreateLyrics request)
    {
        ResponseLyrics lyrics = await clientApi.CreateLyrics(request);
        await ReadLibraryAgain();

        return lyrics;
    }

    public async Task<ResponseLyricsLimits> GetLimits()
    {
        return await clientApi.GetLyricsLimits();
    }

    public async Task Delete(List<Guid> idList)
    {
        if (idList.Count == 0) return;

        await clientApi.DeleteLyrics(idList);
        await ReadLibraryAgain();
    }

    // The lyrics are stored whatever happens here, so a library that cannot be read now (offline) is left for the next sync and does not fail the call.
    private async Task ReadLibraryAgain()
    {
        try
        {
            await serviceSync.SyncLibrary();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException) { }
    }
}
