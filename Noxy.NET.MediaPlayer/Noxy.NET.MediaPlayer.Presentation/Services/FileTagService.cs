using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Application.Extensions;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Metadata;
using Noxy.NET.MediaPlayer.Domain.Extensions;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class FileTagService(
    IFileStore storeFile,
    IMetadataStore storeMetadata,
    IMetadataListStore storeMetadataList,
    IMediaTagWritingService serviceMediaTagWriting,
    IMediaTagReadingService serviceMediaTagReading,
    IArtService serviceArt,
    IFileUseService serviceFileUse,
    IPlayerService servicePlayer,
    ILogger<FileTagService> logger) : IFileTagService
{
    // One check or write at a time, so no file is read while it is being written.
    private readonly SemaphoreSlim _gate = new(1, 1);

    // The media files whose tags a check found different, with the TimeModified the check was made for. Not stored: a start checks them again.
    private readonly Lock _differenceLock = new();
    private readonly Dictionary<Guid, DateTime> _differenceMap = [];

    public event Action? Changed;

    public async Task CheckFiles()
    {
        // The gate is taken inside, for one file at a time.
        if (await Check()) Changed?.Invoke();
    }

    public async Task<List<Guid>> GetOutdatedIDList()
    {
        List<KeyValuePair<Guid, DateTime>> differenceList;
        lock (_differenceLock) differenceList = [.. _differenceMap];

        // Nothing differs: the common case, which must not read the library, because the state bridge asks after every change of a download.
        if (differenceList.Count == 0) return [];

        Dictionary<Guid, FileState> stateMap = (await storeMetadata.GetFileStateList()).ToDictionary(x => x.MediaFileID);
        List<Guid> idList = [];
        foreach ((Guid id, DateTime checkedTimeModified) in differenceList)
        {
            ResponseMediaFile? media = await storeMetadata.GetMediaFile(id);
            if (media is not null && media.TimeModified == checkedTimeModified && stateMap.TryGetValue(id, out FileState? state) && state.State == FileSyncStateEnum.OnDevice && state.TagTimeModified != media.TimeModified) idList.Add(id);
        }

        return idList;
    }

    public async Task<BulkResult> Update(List<Guid> mediaFileIDList)
    {
        int succeededCount = 0;
        List<Guid> failedList = [];
        string? message = null;

        // The names and albums are read once. The gate is taken for one file at a time, so a song that is about to play waits for the file being written, not for the whole list.
        (Dictionary<Guid, string> artistNameMap, Dictionary<Guid, string> genreNameMap) = await LoadNameMapPair();
        Dictionary<Guid, ResponseAlbum> albumMap = (await storeMetadataList.Album.GetList()).ToDictionary(x => x.ID);
        Dictionary<Guid, byte[]?> pictureMap = [];

        foreach (Guid id in mediaFileIDList.Distinct())
        {
            await _gate.WaitAsync();
            try
            {
                ResponseMediaFile? media = await storeMetadata.GetMediaFile(id);
                FileState? state = (await storeMetadata.GetFileStateList()).FirstOrDefault(x => x.MediaFileID == id);
                if (media is null || state is not { State: FileSyncStateEnum.OnDevice } || await storeFile.GetPath(id) is null)
                {
                    failedList.Add(id);
                    message ??= PresentationTexts.ActionMessageNotOnDevice;
                    continue;
                }

                MediaTagValues? values = media.ToTagValues(artistNameMap, genreNameMap);
                if (values is null)
                {
                    failedList.Add(id);
                    message ??= PresentationTexts.ActionMessageMetadataNotLoaded;
                    continue;
                }

                (bool isPictureAvailable, byte[]? picture) = await GetPicture(media, albumMap, pictureMap);
                if (!isPictureAvailable)
                {
                    failedList.Add(id);
                    message ??= PresentationTexts.ActionMessageUpdateFileFailed;
                    continue;
                }

                // The write swaps a copy over the file, which breaks a decode that is reading it. A file that is loaded but paused is let go of for the write and loaded again at the same position; one that plays waits, and is written once the player moves on.
                TimeSpan? releasedPosition = null;
                bool isWriting = serviceFileUse.TryBeginWrite(id);
                if (!isWriting)
                {
                    releasedPosition = await servicePlayer.ReleaseForWrite(id);
                    isWriting = releasedPosition is not null && serviceFileUse.TryBeginWrite(id);
                }

                if (!isWriting)
                {
                    if (releasedPosition is { } position) await servicePlayer.ReloadAfterWrite(id, position);

                    failedList.Add(id);
                    message ??= PresentationTexts.ActionMessageFileInUse;
                    continue;
                }

                try
                {
                    await Task.Run(() => storeFile.Rewrite(id, path => serviceMediaTagWriting.Write(path, values, picture)));
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    // The exception type only: its message can quote what was in the file.
                    logger.LogWarning("The metadata could not be written to a file ({ExceptionType}).", exception.GetType().Name);
                    failedList.Add(id);
                    message ??= exception is StorageFullException ? PresentationTexts.DownloadDiskFull : PresentationTexts.ActionMessageUpdateFileFailed;
                    continue;
                }
                finally
                {
                    serviceFileUse.EndWrite(id);
                    if (releasedPosition is { } reloadPosition) await servicePlayer.ReloadAfterWrite(id, reloadPosition);
                }

                // The time of the media file as it was read before the write: an edit that arrived meanwhile leaves the file out of date.
                await storeMetadata.SaveFileState(state with { TagTimeModified = media.TimeModified });
                lock (_differenceLock) _differenceMap.Remove(id);
                succeededCount++;
            }
            finally
            {
                _gate.Release();
            }
        }

        if (succeededCount > 0) Changed?.Invoke();

        return new(succeededCount, failedList, message);
    }

    public async Task<BulkResult> UpdateOutdated()
    {
        return await Update(await GetOutdatedIDList());
    }

    public async Task PrepareForPlay(Guid mediaFileID)
    {
        // A file that needs nothing starts at once, not after a check or a write that is going on for other files. Asked again inside the gate, because what it needs can change while it waits.
        if (await FindOutdated(mediaFileID) is null) return;

        bool changed = false;
        await _gate.WaitAsync();
        try
        {
            if (await FindOutdated(mediaFileID) is not var (media, state)) return;

            string? path = await storeFile.GetPath(mediaFileID);
            (Dictionary<Guid, string> artistNameMap, Dictionary<Guid, string> genreNameMap) = await LoadNameMapPair();
            MediaTagValues? values = media.ToTagValues(artistNameMap, genreNameMap);
            if (path is null || values is null) return;

            Dictionary<Guid, ResponseAlbum> albumMap = (await storeMetadataList.Album.GetList()).ToDictionary(x => x.ID);
            (bool isPictureAvailable, byte[]? picture) = await GetPicture(media, albumMap, []);
            if (!isPictureAvailable) return;

            MediaTagSet? tags = await ReadTags(path);
            if (tags is null) return;

            // Unreadable tags count as different, as in a check: the write puts the right ones in.
            if (!tags.Matches(values, picture))
            {
                await Task.Run(() => storeFile.Rewrite(mediaFileID, filePath => serviceMediaTagWriting.Write(filePath, values, picture)));
            }

            // The time of the media file as it was read before the write: an edit that arrived meanwhile leaves the file out of date.
            await storeMetadata.SaveFileState(state with { TagTimeModified = media.TimeModified });
            lock (_differenceLock) _differenceMap.Remove(mediaFileID);
            changed = true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The exception type only: its message can quote what was in the file.
            logger.LogWarning("A file could not be prepared for playing ({ExceptionType}).", exception.GetType().Name);
        }
        finally
        {
            _gate.Release();
        }

        if (changed) Changed?.Invoke();
    }

    // The media file and the state of a file that is on the device and whose recorded tag time is not the media file's TimeModified; null when it is not, or the file is not on the device.
    private async Task<(ResponseMediaFile Media, FileState State)?> FindOutdated(Guid mediaFileID)
    {
        ResponseMediaFile? media = await storeMetadata.GetMediaFile(mediaFileID);
        FileState? state = (await storeMetadata.GetFileStateList()).FirstOrDefault(x => x.MediaFileID == mediaFileID);
        if (media is null || state is not { State: FileSyncStateEnum.OnDevice } || state.TagTimeModified == media.TimeModified) return null;

        return (media, state);
    }

    private async Task<bool> Check()
    {
        List<FileState> stateList = await storeMetadata.GetFileStateList();
        Dictionary<Guid, ResponseMediaFile> mediaMap = (await storeMetadata.GetMediaFileList()).ToDictionary(x => x.ID);
        HashSet<Guid> onDeviceSet = [.. stateList.Where(x => x.State == FileSyncStateEnum.OnDevice).Select(x => x.MediaFileID)];

        // A file that left the device or was downloaded again is read again when it is back.
        bool changed = ForgetDifferences(onDeviceSet);

        (Dictionary<Guid, string> artistNameMap, Dictionary<Guid, string> genreNameMap) = await LoadNameMapPair();
        Dictionary<Guid, ResponseAlbum> albumMap = (await storeMetadataList.Album.GetList()).ToDictionary(x => x.ID);
        Dictionary<Guid, byte[]?> pictureMap = [];
        foreach (FileState state in stateList.Where(x => x.State == FileSyncStateEnum.OnDevice))
        {
            if (!mediaMap.TryGetValue(state.MediaFileID, out ResponseMediaFile? media) || state.TagTimeModified == media.TimeModified) continue;
            if (IsKnownDifferent(state.MediaFileID, media.TimeModified)) continue;

            // One file at a time, so a song that is about to play waits for one read, not for the whole run.
            await _gate.WaitAsync();
            try
            {
                // What the list said may be old by now (a start wrote the file, or it left the device): the state is asked again, so a stale one is never saved back.
                if (await FindOutdated(state.MediaFileID) is not var (_, current) || current.TagTimeModified == media.TimeModified) continue;

                string? path = await storeFile.GetPath(state.MediaFileID);
                MediaTagValues? values = media.ToTagValues(artistNameMap, genreNameMap);
                if (path is null || values is null) continue;

                // An album picture that cannot be had now leaves the file unchecked, so a failed request never flags it.
                (bool isAvailable, byte[]? picture) = await GetPicture(media, albumMap, pictureMap);
                if (!isAvailable) continue;

                MediaTagSet? tags = await ReadTags(path);
                if (tags is null) continue;

                if (tags.Matches(values, picture))
                {
                    await storeMetadata.SaveFileState(current with { TagTimeModified = media.TimeModified });
                    lock (_differenceLock) _differenceMap.Remove(state.MediaFileID);
                }
                else
                {
                    lock (_differenceLock) _differenceMap[state.MediaFileID] = media.TimeModified;
                }

                changed = true;
            }
            finally
            {
                _gate.Release();
            }
        }

        return changed;
    }

    // The picture the file of a media file should carry. Available with no picture when its album has none (nothing to compare or write); not available when the album has one that cannot be had now. An album is asked once for each call.
    private async Task<(bool IsAvailable, byte[]? Picture)> GetPicture(ResponseMediaFile media, Dictionary<Guid, ResponseAlbum> albumMap, Dictionary<Guid, byte[]?> pictureMap)
    {
        if (media.AlbumID is not { } albumID || !albumMap.TryGetValue(albumID, out ResponseAlbum? album) || album.TimeArtModified is null) return (true, null);

        if (!pictureMap.TryGetValue(albumID, out byte[]? picture)) pictureMap[albumID] = picture = await serviceArt.GetAlbumArt(albumID);

        return (picture is not null, picture);
    }

    private bool ForgetDifferences(HashSet<Guid> onDeviceSet)
    {
        lock (_differenceLock)
        {
            List<Guid> goneList = [.. _differenceMap.Keys.Where(x => !onDeviceSet.Contains(x))];
            foreach (Guid id in goneList) _differenceMap.Remove(id);

            return goneList.Count > 0;
        }
    }

    private bool IsKnownDifferent(Guid mediaFileID, DateTime timeModified)
    {
        lock (_differenceLock) return _differenceMap.TryGetValue(mediaFileID, out DateTime known) && known == timeModified;
    }

    // Null when the file cannot be opened right now (locked): it stays unchecked and is tried again next time.
    private async Task<MediaTagSet?> ReadTags(string path)
    {
        try
        {
            return await Task.Run(() => serviceMediaTagReading.Read(path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("The tags of a file could not be read ({ExceptionType}).", exception.GetType().Name);
            return null;
        }
    }

    private async Task<(Dictionary<Guid, string> ArtistNameMap, Dictionary<Guid, string> GenreNameMap)> LoadNameMapPair()
    {
        Dictionary<Guid, string> artistNameMap = (await storeMetadataList.Artist.GetList()).ToDictionary(x => x.ID, x => x.Name);
        Dictionary<Guid, string> genreNameMap = (await storeMetadataList.Genre.GetList()).ToDictionary(x => x.ID, x => x.Name);

        return (artistNameMap, genreNameMap);
    }
}
