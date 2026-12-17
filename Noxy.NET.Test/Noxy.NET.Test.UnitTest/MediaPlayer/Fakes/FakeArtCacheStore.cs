using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeArtCacheStore : IArtCacheStore
{
    // The copy of each picture at full size, and at small size.
    public Dictionary<Guid, (DateTime Version, byte[] Bytes)> CopyList { get; } = [];
    public Dictionary<Guid, (DateTime Version, byte[] Bytes)> SmallCopyList { get; } = [];
    public List<Guid> DeletedList { get; } = [];
    public int SaveCount { get; private set; }
    public int ClearCount { get; private set; }

    public Task<byte[]?> Get(Guid albumID, DateTime version, ArtResolutionEnum resolution)
    {
        return Task.FromResult(MapOf(resolution).TryGetValue(albumID, out (DateTime Version, byte[] Bytes) copy) && copy.Version == version ? copy.Bytes : null);
    }

    public Task Save(Guid albumID, DateTime version, ArtResolutionEnum resolution, byte[] bytes)
    {
        SaveCount++;
        MapOf(resolution)[albumID] = (version, bytes);
        return Task.CompletedTask;
    }

    public Task Delete(Guid albumID)
    {
        DeletedList.Add(albumID);
        CopyList.Remove(albumID);
        SmallCopyList.Remove(albumID);
        return Task.CompletedTask;
    }

    public Task Clear()
    {
        ClearCount++;
        CopyList.Clear();
        SmallCopyList.Clear();
        return Task.CompletedTask;
    }

    private Dictionary<Guid, (DateTime Version, byte[] Bytes)> MapOf(ArtResolutionEnum resolution)
    {
        return resolution == ArtResolutionEnum.Small ? SmallCopyList : CopyList;
    }
}
