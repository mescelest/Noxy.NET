using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
// Which picture: whose it is, in which version and at which size. A changed picture is another key, so a blob is never replaced under a view that still shows it. (A using alias names its types in full.)
using ArtKey = (Noxy.NET.MediaPlayer.Presentation.Enums.ArtKindEnum Kind, System.Guid ID, System.DateTime Version, Noxy.NET.MediaPlayer.Domain.Enums.ArtResolutionEnum Resolution);

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public sealed class ArtBlobService(IArtService serviceArt, IBlobUriStore storeBlobUri) : IArtBlobService
{
    private readonly Lock _lock = new();

    // The short address of each picture that was made. The picture's data is not kept: only the address.
    private readonly Dictionary<ArtKey, string> _madeMap = [];

    // Calls for the same picture share the one request: a table asks for the same album once for every row.
    private readonly Dictionary<ArtKey, Lazy<Task<string?>>> _makingMap = [];

    private bool _isDisposed;

    public async Task<string?> GetAlbumUri(Guid albumID, ArtResolutionEnum resolution)
    {
        if (await serviceArt.GetAlbumArtVersion(albumID) is not { } version) return null;

        return await Get((ArtKindEnum.Album, albumID, version, resolution), () => serviceArt.GetAlbumArtUri(albumID, resolution));
    }

    public Task<string?> GetPlaylistUri(Guid playlistID, DateTime version, ArtResolutionEnum resolution) => Get((ArtKindEnum.Playlist, playlistID, version, resolution), () => serviceArt.GetPlaylistArtUri(playlistID, version, resolution));

    // The picture's data is asked for only when there is no blob for that version yet.
    private async Task<string?> Get(ArtKey key, Func<Task<string?>> getDataUri)
    {
        Lazy<Task<string?>>? making;
        lock (_lock)
        {
            if (_isDisposed) return null;

            if (_madeMap.TryGetValue(key, out string? blobUri)) return blobUri;

            if (!_makingMap.TryGetValue(key, out making))
            {
                making = new(() => Make(key, getDataUri));
                _makingMap[key] = making;
            }
        }

        return await making.Value;
    }

    // Never throws for a picture that cannot be had: the caller shows the default tile, and asks again at its next render.
    private async Task<string?> Make(ArtKey key, Func<Task<string?>> getDataUri)
    {
        string? blobUri = null;
        try
        {
            string? dataUri = await getDataUri();
            if (dataUri is not null) blobUri = await storeBlobUri.Create(dataUri);
        }
        catch (Exception)
        {
            // The picture cannot be read or the page cannot keep it now: nothing is remembered, so the next call tries again.
        }

        bool isDisposed;
        lock (_lock)
        {
            _makingMap.Remove(key);
            isDisposed = _isDisposed;
            if (blobUri is not null && !isDisposed) _madeMap[key] = blobUri;
        }

        if (blobUri is null) return null;

        // The page is gone while the blob was being made: nobody will let go of it but this call.
        if (isDisposed)
        {
            await Revoke(blobUri);
            return null;
        }

        return blobUri;
    }

    // A picture that is already gone with its page is no failure of the caller.
    private async Task Revoke(string blobUri)
    {
        try
        {
            await storeBlobUri.Revoke(blobUri);
        }
        catch (Exception)
        {
            // Nothing to let go of any more.
        }
    }

    public async ValueTask DisposeAsync()
    {
        List<string> blobUriList;
        lock (_lock)
        {
            if (_isDisposed) return;

            _isDisposed = true;
            blobUriList = [.. _madeMap.Values];
            _madeMap.Clear();
        }

        foreach (string blobUri in blobUriList) await Revoke(blobUri);
    }
}
