using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Application.Services;

public class SmallArtService(IArtStorageService serviceArtStorage, IThumbnailService serviceThumbnail, IOptions<ConfigArt> optionsArt) : ISmallArtService
{
    private readonly ConcurrentDictionary<Guid, Lazy<Task<byte[]?>>> _makingMap = [];

    public async Task<byte[]?> GetSmall(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (await ReadAll(serviceArtStorage.OpenSmallArt(id), cancellationToken) is { } saved) return saved;

        Lazy<Task<byte[]?>> making = _makingMap.GetOrAdd(id, key => new(() => Make(key)));
        try
        {
            return await making.Value.WaitAsync(cancellationToken);
        }
        finally
        {
            _makingMap.TryRemove(new KeyValuePair<Guid, Lazy<Task<byte[]?>>>(id, making));
        }
    }

    // The work belongs to every caller that waits for it, so one caller going away does not stop it.
    private async Task<byte[]?> Make(Guid id)
    {
        // Another call may have finished between the caller's look at the file and this one starting.
        if (await ReadAll(serviceArtStorage.OpenSmallArt(id), CancellationToken.None) is { } saved) return saved;

        if (await ReadAll(serviceArtStorage.OpenArt(id), CancellationToken.None) is not { } full) return null;

        int maxPixels = optionsArt.Value.SmallThumbnailMaxPixels;
        byte[]? small = await Task.Run(() => serviceThumbnail.CreateThumbnail(full, maxPixels));
        if (small is null) return null;

        await serviceArtStorage.SaveSmallArt(id, small);
        return small;
    }

    private static async Task<byte[]?> ReadAll(Stream? stream, CancellationToken cancellationToken)
    {
        if (stream is null) return null;

        await using (stream)
        {
            using MemoryStream copy = new();
            await stream.CopyToAsync(copy, cancellationToken);
            return copy.ToArray();
        }
    }
}
