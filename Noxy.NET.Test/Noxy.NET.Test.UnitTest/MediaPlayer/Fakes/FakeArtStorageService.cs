using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeArtStorageService : IArtStorageService
{
    public Dictionary<Guid, byte[]> AlbumArtList { get; } = [];
    public Dictionary<Guid, byte[]> SmallArtList { get; } = [];
    public List<Guid> DeletedAlbumIDList { get; } = [];
    public Exception? Failure { get; set; }

    public Task SaveArt(Guid albumID, byte[] jpeg, CancellationToken cancellationToken = default)
    {
        if (Failure is not null) throw Failure;

        AlbumArtList[albumID] = jpeg;
        SmallArtList.Remove(albumID);
        return Task.CompletedTask;
    }

    public Stream? OpenArt(Guid albumID)
    {
        return AlbumArtList.TryGetValue(albumID, out byte[]? bytes) ? new MemoryStream(bytes) : null;
    }

    public Task SaveSmallArt(Guid albumID, byte[] jpeg, CancellationToken cancellationToken = default)
    {
        if (Failure is not null) throw Failure;

        SmallArtList[albumID] = jpeg;
        return Task.CompletedTask;
    }

    public Stream? OpenSmallArt(Guid albumID)
    {
        return SmallArtList.TryGetValue(albumID, out byte[]? bytes) ? new MemoryStream(bytes) : null;
    }

    public void DeleteArt(Guid albumID)
    {
        DeletedAlbumIDList.Add(albumID);
        AlbumArtList.Remove(albumID);
        SmallArtList.Remove(albumID);
    }
}
