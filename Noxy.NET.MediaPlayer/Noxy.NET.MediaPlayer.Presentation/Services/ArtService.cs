using System.Collections.Concurrent;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class ArtService : IArtService
{
    private const string DataUriPrefix = "data:image/jpeg;base64,";

    private readonly IApiClient _clientApi;
    private readonly IArtCacheStore _storeArtCache;
    private readonly IMetadataListStore _storeMetadataList;

    // The version of an album the server said it has no picture for: not asked again until the album's art time changes.
    private readonly ConcurrentDictionary<Guid, DateTime> _missingMap = [];

    // The art time each album had the last time it was asked about (null for none), to tell what changed in a sync.
    private readonly ConcurrentDictionary<Guid, DateTime?> _knownMap = [];

    // No picture is kept here once it is returned: what shows one keeps it itself, and the copy on the device is read again when it is asked for.
    private readonly ConcurrentDictionary<(Guid AlbumID, DateTime Version, ArtResolutionEnum Resolution), Lazy<Task<byte[]?>>> _loadingMap = [];

    public ArtService(IApiClient clientApi, IArtCacheStore storeArtCache, IMetadataListStore storeMetadataList, IMetadataSyncService serviceMetadataSync)
    {
        _clientApi = clientApi;
        _storeArtCache = storeArtCache;
        _storeMetadataList = storeMetadataList;

        serviceMetadataSync.Changed += OnMetadataChanged;
    }

    public event Action? Changed;

    public async Task<DateTime?> GetAlbumArtVersion(Guid albumID)
    {
        List<ResponseAlbum> albumList = await _storeMetadataList.Album.GetList();
        ResponseAlbum? album = albumList.FirstOrDefault(x => x.ID == albumID);
        DateTime? version = album?.TimeArtModified;
        _knownMap[albumID] = version;

        return version;
    }

    public async Task<string?> GetAlbumArtUri(Guid albumID, ArtResolutionEnum resolution)
    {
        byte[]? bytes = await GetAlbumArtBytes(albumID, resolution);

        return bytes is null ? null : DataUriPrefix + Convert.ToBase64String(bytes);
    }

    public Task<byte[]?> GetAlbumArt(Guid albumID) => GetAlbumArtBytes(albumID, ArtResolutionEnum.Full);

    public async Task<string?> GetPlaylistArtUri(Guid playlistID, DateTime version, ArtResolutionEnum resolution)
    {
        if (_missingMap.TryGetValue(playlistID, out DateTime missing) && missing == version) return null;

        byte[]? bytes = await Share(playlistID, version, resolution, _clientApi.GetPlaylistArt);

        return bytes is null ? null : DataUriPrefix + Convert.ToBase64String(bytes);
    }

    private async Task<byte[]?> GetAlbumArtBytes(Guid albumID, ArtResolutionEnum resolution)
    {
        if (await GetAlbumArtVersion(albumID) is not { } version) return null;
        if (_missingMap.TryGetValue(albumID, out DateTime missing) && missing == version) return null;

        return await Share(albumID, version, resolution, _clientApi.GetAlbumArt);
    }

    // Calls for the same picture at the same size share the one request.
    private async Task<byte[]?> Share(Guid id, DateTime version, ArtResolutionEnum resolution, Func<Guid, ArtResolutionEnum, Task<byte[]?>> download)
    {
        Lazy<Task<byte[]?>> loading = _loadingMap.GetOrAdd((id, version, resolution), key => new(() => Load(key.AlbumID, key.Version, key.Resolution, download)));
        try
        {
            return await loading.Value;
        }
        finally
        {
            _loadingMap.TryRemove(new KeyValuePair<(Guid AlbumID, DateTime Version, ArtResolutionEnum Resolution), Lazy<Task<byte[]?>>>((id, version, resolution), loading));
        }
    }

    // Never throws for a picture that cannot be had: the caller shows the default tile.
    private async Task<byte[]?> Load(Guid albumID, DateTime version, ArtResolutionEnum resolution, Func<Guid, ArtResolutionEnum, Task<byte[]?>> download)
    {
        try
        {
            byte[]? bytes = await _storeArtCache.Get(albumID, version, resolution);
            if (bytes is null)
            {
                bytes = await download(albumID, resolution);
                if (bytes is null)
                {
                    // No picture is no picture at any size.
                    _missingMap[albumID] = version;
                    return null;
                }

                await _storeArtCache.Save(albumID, version, resolution, bytes);
            }

            return bytes;
        }
        catch (Exception)
        {
            // The network or the disk failed: the old copy stays, and the next call tries again.
            return null;
        }
    }

    private void OnMetadataChanged()
    {
        // The sync raises this from wherever it ran, so the work goes on its own and a failure there never reaches it.
        _ = RefreshAfterSync();
    }

    private async Task RefreshAfterSync()
    {
        try
        {
            List<ResponseAlbum> albumList = await _storeMetadataList.Album.GetList();
            bool changed = false;

            foreach ((Guid albumID, DateTime? known) in _knownMap.ToList())
            {
                ResponseAlbum? album = albumList.FirstOrDefault(x => x.ID == albumID);
                if (album is null)
                {
                    await Forget(albumID);
                    changed = true;
                }
                else if (album.TimeArtModified != known)
                {
                    _knownMap[albumID] = album.TimeArtModified;
                    _missingMap.TryRemove(albumID, out _);
                    changed = true;
                }
            }

            if (changed) Changed?.Invoke();
        }
        catch (Exception)
        {
            // What shows a picture asks again at its next render, so a missed refresh costs nothing that stays.
        }
    }

    private async Task Forget(Guid albumID)
    {
        _knownMap.TryRemove(albumID, out _);
        _missingMap.TryRemove(albumID, out _);
        await _storeArtCache.Delete(albumID);
    }
}
