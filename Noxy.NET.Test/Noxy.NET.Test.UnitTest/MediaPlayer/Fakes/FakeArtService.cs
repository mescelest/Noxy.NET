using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeArtService : IArtService
{
    public event Action? Changed;

    // The picture of each album; an album that is not in the map, or maps to null, has none to give.
    public Dictionary<Guid, byte[]?> PictureMap { get; } = [];

    // The albums whose picture was asked for, in order.
    public List<Guid> RequestList { get; } = [];

    // The version of each album's picture. An album that is not in the map has the epoch when it has picture bytes in PictureMap, and none when it has not.
    public Dictionary<Guid, DateTime?> VersionMap { get; } = [];

    // The albums whose version was asked for, in order.
    public List<Guid> VersionRequestList { get; } = [];

    // Every call for a picture's data address (album or playlist), by ID, in order.
    public List<Guid> UriRequestList { get; } = [];

    // The size each of those calls asked for, in the same order.
    public List<ArtResolutionEnum> UriResolutionList { get; } = [];

    // The data address of each playlist's picture; a playlist that is not in the map has none.
    public Dictionary<Guid, string?> PlaylistUriMap { get; } = [];

    // When set, GetAlbumArtUri waits for it, so a test can have many calls in flight at once.
    public TaskCompletionSource? Gate { get; set; }

    // When set, the next call for a data address throws it, once.
    public Exception? UriFailure { get; set; }

    public Task<DateTime?> GetAlbumArtVersion(Guid albumID)
    {
        VersionRequestList.Add(albumID);
        if (VersionMap.TryGetValue(albumID, out DateTime? version)) return Task.FromResult(version);

        return Task.FromResult<DateTime?>(PictureMap.GetValueOrDefault(albumID) is null ? null : DateTime.UnixEpoch);
    }

    public async Task<string?> GetAlbumArtUri(Guid albumID, ArtResolutionEnum resolution)
    {
        UriRequestList.Add(albumID);
        UriResolutionList.Add(resolution);
        if (Gate is { } gate) await gate.Task;
        ThrowUriFailure();

        return PictureMap.GetValueOrDefault(albumID) is { } bytes ? $"data:image/jpeg;base64,{Convert.ToBase64String(bytes)}" : null;
    }

    public Task<byte[]?> GetAlbumArt(Guid albumID)
    {
        RequestList.Add(albumID);

        return Task.FromResult(PictureMap.GetValueOrDefault(albumID));
    }

    public void RaiseChanged()
    {
        Changed?.Invoke();
    }

    public Task<string?> GetPlaylistArtUri(Guid playlistID, DateTime version, ArtResolutionEnum resolution)
    {
        UriRequestList.Add(playlistID);
        UriResolutionList.Add(resolution);
        ThrowUriFailure();

        return Task.FromResult(PlaylistUriMap.GetValueOrDefault(playlistID));
    }

    private void ThrowUriFailure()
    {
        if (UriFailure is not { } failure) return;

        UriFailure = null;
        throw failure;
    }
}
