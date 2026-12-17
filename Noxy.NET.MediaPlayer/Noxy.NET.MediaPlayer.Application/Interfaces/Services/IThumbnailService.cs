namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IThumbnailService
{
    // At most the configured thumbnail size on its longest side.
    byte[]? CreateThumbnail(byte[] image);

    // At most the given size on its longest side, whatever the configured one is.
    byte[]? CreateThumbnail(byte[] image, int maxPixels);
}
