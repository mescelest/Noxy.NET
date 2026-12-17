using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeThumbnailService : IThumbnailService
{
    public List<byte[]> ImageList { get; } = [];

    // What every call returns: null means the bytes are not an image.
    public byte[]? Result { get; set; } = [0xFF, 0xD8, 9, 9];

    // When set, a call waits for it before it answers, so a test can hold many callers in flight.
    public ManualResetEventSlim? Gate { get; set; }

    // The size each call asked for; null for a call that used the configured size.
    public List<int?> MaxPixelsList { get; } = [];

    public byte[]? CreateThumbnail(byte[] image)
    {
        ImageList.Add(image);
        MaxPixelsList.Add(null);
        return Result;
    }

    public byte[]? CreateThumbnail(byte[] image, int maxPixels)
    {
        ImageList.Add(image);
        MaxPixelsList.Add(maxPixels);
        Gate?.Wait();
        return Result;
    }
}
