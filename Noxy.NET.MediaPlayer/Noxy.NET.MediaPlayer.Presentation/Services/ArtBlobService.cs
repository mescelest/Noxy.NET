using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public sealed class ArtBlobService(IArtService serviceArt, IBlobUriStore storeBlobUri) : IArtBlobService
{
    // Which picture: an album has one at a time (its version is the one the metadata says now), a playlist can be shown in more than one version at once, so its version is part of the key.
    private readonly record struct ArtKey(ArtKindEnum Kind, Guid ID, DateTime? Version);

    // A picture that is kept: the data address it was made from (the same data address is the same picture) and the number of the call that made it, so an older call never replaces a newer one.
    private sealed record Made(string DataUri, string BlobUri, long Ticket);

    // A picture that is being made, for the calls that ask for the same data address meanwhile.
    private sealed record Making(string DataUri, long Ticket, Lazy<Task<string?>> Loading);

    private readonly Lock _lock = new();
    private readonly Dictionary<ArtKey, Made> _madeMap = [];
    private readonly Dictionary<ArtKey, Making> _makingMap = [];
    private long _ticket;
    private bool _isDisposed;

    public Task<string?> GetAlbumUri(Guid albumID) => Load(new(ArtKindEnum.Album, albumID, null), () => serviceArt.GetAlbumArtUri(albumID));

    public Task<string?> GetPlaylistUri(Guid playlistID, DateTime version) => Load(new(ArtKindEnum.Playlist, playlistID, version), () => serviceArt.GetPlaylistArtUri(playlistID, version));

    // Asks for the picture now, so what a call gets is what the picture is at that moment. A picture that cannot be had gives null (the default tile) and is asked for again at the next call; a failure of the art service itself reaches the caller, as it did before.
    private async Task<string?> Load(ArtKey key, Func<Task<string?>> getDataUri)
    {
        if (IsDisposed) return null;

        string? dataUri = await getDataUri();
        if (dataUri is null) return await Forget(key);

        Lazy<Task<string?>> loading;
        lock (_lock)
        {
            if (_isDisposed) return null;

            if (_madeMap.TryGetValue(key, out Made? made) && string.Equals(made.DataUri, dataUri, StringComparison.Ordinal)) return made.BlobUri;

            if (_makingMap.TryGetValue(key, out Making? making) && string.Equals(making.DataUri, dataUri, StringComparison.Ordinal))
            {
                loading = making.Loading;
            }
            else
            {
                long ticket = ++_ticket;
                loading = new(() => Make(key, dataUri, ticket));
                _makingMap[key] = new(dataUri, ticket, loading);
            }
        }

        return await loading.Value;
    }

    private async Task<string?> Make(ArtKey key, string dataUri, long ticket)
    {
        string blobUri;
        try
        {
            blobUri = await storeBlobUri.Create(dataUri);
        }
        catch (Exception)
        {
            // The page cannot keep it now: nothing is remembered, so the next call tries again.
            FinishMaking(key, ticket);
            return null;
        }

        string? old = null;
        string? result = blobUri;
        bool isStale = false;
        lock (_lock)
        {
            if (_makingMap.TryGetValue(key, out Making? making) && making.Ticket == ticket) _makingMap.Remove(key);

            if (_isDisposed)
            {
                isStale = true;
                result = null;
            }
            else if (_madeMap.TryGetValue(key, out Made? made) && made.Ticket > ticket)
            {
                // A call that started later has already kept its picture: the older one must not take its place.
                isStale = true;
                result = made.BlobUri;
            }
            else
            {
                if (made is not null) old = made.BlobUri;

                _madeMap[key] = new(dataUri, blobUri, ticket);
            }
        }

        // The new address exists before the old one goes, so a row that still shows the old one is not left with a broken image.
        if (isStale) await Revoke(blobUri);
        if (old is not null) await Revoke(old);

        return result;
    }

    private void FinishMaking(ArtKey key, long ticket)
    {
        lock (_lock)
        {
            if (_makingMap.TryGetValue(key, out Making? making) && making.Ticket == ticket) _makingMap.Remove(key);
        }
    }

    // The picture is gone (the album lost it): the address that showed it is let go and the default tile takes over.
    private async Task<string?> Forget(ArtKey key)
    {
        string? old = null;
        lock (_lock)
        {
            if (_madeMap.Remove(key, out Made? made)) old = made.BlobUri;
        }

        if (old is not null) await Revoke(old);

        return null;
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

    private bool IsDisposed
    {
        get
        {
            lock (_lock) return _isDisposed;
        }
    }

    public async ValueTask DisposeAsync()
    {
        List<string> blobUriList;
        lock (_lock)
        {
            if (_isDisposed) return;

            _isDisposed = true;
            blobUriList = [.. _madeMap.Values.Select(x => x.BlobUri)];
            _madeMap.Clear();
        }

        foreach (string blobUri in blobUriList) await Revoke(blobUri);
    }
}
