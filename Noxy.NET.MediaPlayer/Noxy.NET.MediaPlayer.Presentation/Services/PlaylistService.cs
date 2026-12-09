using Noxy.NET.MediaPlayer.Application.Models;
using Noxy.NET.MediaPlayer.Application.Requests.Playlist;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class PlaylistService(IApiClient clientApi, ISyncService serviceSync, IDownloadService serviceDownload, IMetadataStore storeMetadata, IPlaybackControlService serviceControl) : IPlaylistService
{
    // What a playlist was before the first change that is still on its way, and how many are.
    private sealed record Pending(ResponsePlaylist? Summary, ResponsePlaylistDetail? Detail)
    {
        public int Count { get; set; }
    }

    private readonly Dictionary<Guid, Pending> _pendingMap = [];

    public async Task<ResponsePlaylist> Create(string name, bool allowDuplicates = true, int? artHue = null)
    {
        ResponsePlaylist playlist = await clientApi.CreatePlaylist(new() { Name = name.Trim(), AllowDuplicates = allowDuplicates, ArtHue = artHue });
        await serviceSync.ApplyPlaylistUpdated(playlist);

        return playlist;
    }

    public async Task<List<ResponsePlaylist>> GetListByMedia(Guid mediaFileID)
    {
        return await clientApi.GetMediaPlaylistList(mediaFileID);
    }

    public async Task Open(Guid id)
    {
        await serviceSync.SyncPlaylistDetail(id);
    }

    public async Task DownloadAll(Guid id)
    {
        await DownloadMissing(id);
    }

    public async Task Play(Guid id, Guid? startEntryID = null)
    {
        await serviceControl.StartPlaylist(id, startEntryID);
    }

    public async Task Rename(Guid id, string name)
    {
        await Update(id, new() { Name = new(name.Trim()) });
    }

    public async Task SetAllowDuplicates(Guid id, bool allow)
    {
        await Update(id, new() { AllowDuplicates = new(allow) });
    }

    public async Task Edit(Guid id, string name, bool allowDuplicates, Optional<int?> artHue = default)
    {
        await Update(id, new() { Name = new(name.Trim()), AllowDuplicates = new(allowDuplicates), ArtHue = artHue });
    }

    public async Task SetArt(Guid id, PickedPicture? picture)
    {
        ResponsePlaylist answer = picture is null ? await clientApi.RemovePlaylistArt(id) : await clientApi.SetPlaylistArt(id, picture.Bytes, picture.ContentType);
        await serviceSync.ApplyPlaylistUpdated(answer);
    }

    public async Task RemoveEntryList(Guid id, List<Guid> entryIDList)
    {
        if (entryIDList.Count == 0) return;

        await Write(id,
            (_, detail) => detail is null ? Task.CompletedTask : Show(detail, [.. detail.EntryList.OrderBy(x => x.Position).Where(x => !entryIDList.Contains(x.ID))]),
            () => clientApi.RemovePlaylistEntryList(id, new() { EntryIDList = [.. entryIDList] }),
            Save);
    }

    public async Task MoveEntry(Guid id, Guid entryID, int newPosition)
    {
        await Write(id,
            (_, detail) =>
            {
                if (detail?.EntryList.FirstOrDefault(x => x.ID == entryID) is not { } moved) return Task.CompletedTask;

                List<ResponsePlaylistEntry> entryList = [.. detail.EntryList.OrderBy(x => x.Position).Where(x => x.ID != entryID)];
                entryList.Insert(Math.Clamp(newPosition, 0, entryList.Count), moved);
                return Show(detail, entryList);
            },
            () => clientApi.MovePlaylistEntry(id, entryID, new() { Position = newPosition }),
            Save);
    }

    public async Task Move(Guid id, int newPosition)
    {
        List<ResponsePlaylist> before = [.. (await storeMetadata.GetPlaylistList()).OrderBy(x => x.Position)];
        ResponsePlaylist? moved = before.FirstOrDefault(x => x.ID == id);
        if (moved is not null)
        {
            List<ResponsePlaylist> after = [.. before.Where(x => x.ID != id)];
            after.Insert(Math.Clamp(newPosition, 0, after.Count), moved);
            await serviceSync.ApplyPlaylistOrder([.. after.Select((x, index) => Copy(x, position: index))]);
        }

        List<ResponsePlaylist> answer;
        try
        {
            answer = await clientApi.MovePlaylist(id, new() { Position = newPosition });
        }
        catch (Exception) when (moved is not null)
        {
            await serviceSync.ApplyPlaylistOrder(before);
            throw;
        }

        await serviceSync.ApplyPlaylistOrder(answer);
    }

    public async Task Delete(Guid id)
    {
        await Write(id,
            (summary, _) => summary is null ? Task.CompletedTask : serviceSync.ApplyPlaylistDeleted(id),
            async () =>
            {
                await clientApi.DeletePlaylist(id);
                return id;
            },
            serviceSync.ApplyPlaylistDeleted);
    }

    // The answer of an update is the summary; a held detail is downloaded again by the sync when the summary is newer.
    private async Task Update(Guid id, RequestUpdatePlaylist request)
    {
        await Write(id,
            (summary, _) => summary is null
                ? Task.CompletedTask
                : serviceSync.ApplyPlaylistLocal(Copy(summary,
                    name: request.Name.HasValue ? request.Name.Value : null,
                    allowDuplicates: request.AllowDuplicates.HasValue ? request.AllowDuplicates.Value : null,
                    artHue: request.ArtHue)),
            () => clientApi.UpdatePlaylist(id, request),
            serviceSync.ApplyPlaylistUpdated);
    }

    // Shows a change at once, then sends it. A change the server does not take is undone, and the failure thrown on. While more changes are on their way the answer to an earlier one is not saved: it would undo the later ones until their own answers came.
    private async Task Write<T>(Guid id, Func<ResponsePlaylist?, ResponsePlaylistDetail?, Task> show, Func<Task<T>> send, Func<T, Task> save)
    {
        ResponsePlaylist? summary = (await storeMetadata.GetPlaylistList()).FirstOrDefault(x => x.ID == id);
        ResponsePlaylistDetail? detail = await storeMetadata.GetPlaylistDetail(id);

        if (!_pendingMap.TryGetValue(id, out Pending? pending)) _pendingMap[id] = pending = new(summary, detail);
        pending.Count++;

        T answer;
        try
        {
            await show(summary, detail);
            answer = await send();
        }
        catch
        {
            await Restore(pending);
            throw;
        }
        finally
        {
            if (--pending.Count == 0) _pendingMap.Remove(id);
        }

        if (pending.Count == 0) await save(answer);
    }

    // The detail with these entries in this order. Its time of change stays, so the server's answer counts as newer.
    private async Task Show(ResponsePlaylistDetail detail, List<ResponsePlaylistEntry> entryList)
    {
        ResponsePlaylistDetail changed = new()
        {
            ID = detail.ID,
            Name = detail.Name,
            AllowDuplicates = detail.AllowDuplicates,
            Position = detail.Position,
            EntryCount = entryList.Count,
            Duration = TimeSpan.FromTicks(entryList.Sum(x => x.MediaFile.Duration?.Ticks ?? 0)),
            TimeCreated = detail.TimeCreated,
            TimeModified = detail.TimeModified,
            TimeLastPlayed = detail.TimeLastPlayed,
            ArtHue = detail.ArtHue,
            TimeArtModified = detail.TimeArtModified,
            EntryList = [.. entryList.Select((x, index) => new ResponsePlaylistEntry { ID = x.ID, MediaFileID = x.MediaFileID, Position = index, MediaFile = x.MediaFile })]
        };

        await storeMetadata.SavePlaylistDetail(changed);
        await serviceSync.ApplyPlaylistLocal(changed);
    }

    private async Task Restore(Pending pending)
    {
        if (pending.Summary is { } summary) await storeMetadata.SavePlaylist(summary);
        if (pending.Detail is { } detail) await storeMetadata.SavePlaylistDetail(detail);
        if (pending.Summary is { } shown) await serviceSync.ApplyPlaylistLocal(shown);
    }

    private static ResponsePlaylist Copy(ResponsePlaylist playlist, string? name = null, bool? allowDuplicates = null, int? position = null, Optional<int?> artHue = default)
    {
        return new()
        {
            ID = playlist.ID,
            Name = name ?? playlist.Name,
            AllowDuplicates = allowDuplicates ?? playlist.AllowDuplicates,
            Position = position ?? playlist.Position,
            EntryCount = playlist.EntryCount,
            Duration = playlist.Duration,
            TimeCreated = playlist.TimeCreated,
            TimeModified = playlist.TimeModified,
            TimeLastPlayed = playlist.TimeLastPlayed,
            ArtHue = artHue.HasValue ? artHue.Value : playlist.ArtHue,
            TimeArtModified = playlist.TimeArtModified
        };
    }

    // The detail first, so the summary that follows finds it as new as itself and does not fetch it again.
    private async Task Save(ResponsePlaylistDetail detail)
    {
        await storeMetadata.SavePlaylistDetail(detail);
        await serviceSync.ApplyPlaylistUpdated(detail);
    }

    private async Task DownloadMissing(Guid id)
    {
        ResponsePlaylistDetail? detail = await storeMetadata.GetPlaylistDetail(id);
        if (detail is null) return;

        HashSet<Guid> onDeviceSet = [.. (await storeMetadata.GetFileStateList()).Where(x => x.State == FileSyncStateEnum.OnDevice).Select(x => x.MediaFileID)];
        List<Guid> missingList = [.. detail.EntryList.Select(x => x.MediaFileID).Distinct().Where(x => !onDeviceSet.Contains(x))];
        if (missingList.Count > 0) await serviceDownload.QueueMissing(missingList);
    }
}
