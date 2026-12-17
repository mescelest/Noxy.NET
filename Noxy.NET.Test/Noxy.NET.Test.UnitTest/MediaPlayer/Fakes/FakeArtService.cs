using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeArtService : IArtService
{
    public event Action? Changed;

    // The picture of each album; an album that is not in the map, or maps to null, has none to give.
    public Dictionary<Guid, byte[]?> PictureMap { get; } = [];

    // The albums whose picture was asked for, in order.
    public List<Guid> RequestList { get; } = [];

    // The data address of each playlist's picture; a playlist that is not in the map has none.
    public Dictionary<Guid, string?> PlaylistUriMap { get; } = [];

    // When set, GetAlbumArtUri waits for it, so a test can have many calls in flight at once.
    public TaskCompletionSource? Gate { get; set; }

    public async Task<string?> GetAlbumArtUri(Guid albumID)
    {
        if (Gate is { } gate) await gate.Task;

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

    public Task<string?> GetPlaylistArtUri(Guid playlistID, DateTime version) => Task.FromResult(PlaylistUriMap.GetValueOrDefault(playlistID));
}
