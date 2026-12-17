using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Persistence.Services;

public class ArtStorageService : IArtStorageService
{
    private const string PictureExtension = ".jpg";
    private const string SmallSuffix = ".small";
    private const string TemporaryExtension = ".tmp";

    private readonly string _albumFolder;

    public ArtStorageService(IOptions<ConfigStorage> options)
    {
        _albumFolder = Path.Combine(Path.GetFullPath(options.Value.RootPath), options.Value.AlbumArtFolderName);
        Directory.CreateDirectory(_albumFolder);
    }

    public async Task SaveArt(Guid albumID, byte[] jpeg, CancellationToken cancellationToken = default)
    {
        await Save(PathOf(albumID), jpeg, cancellationToken);
        File.Delete(SmallPathOf(albumID));
    }

    // The picture is small, so it is read whole and the file closed at once: Windows will not replace a file a reader still holds open.
    public Stream? OpenArt(Guid albumID) => Open(PathOf(albumID));

    public Task SaveSmallArt(Guid albumID, byte[] jpeg, CancellationToken cancellationToken = default) => Save(SmallPathOf(albumID), jpeg, cancellationToken);

    public Stream? OpenSmallArt(Guid albumID) => Open(SmallPathOf(albumID));

    public void DeleteArt(Guid albumID)
    {
        File.Delete(PathOf(albumID));
        File.Delete(SmallPathOf(albumID));
    }

    private async Task Save(string path, byte[] jpeg, CancellationToken cancellationToken)
    {
        string temporary = Path.Combine(_albumFolder, $"{Guid.CreateVersion7()}{TemporaryExtension}");

        try
        {
            await File.WriteAllBytesAsync(temporary, jpeg, cancellationToken);
            File.Move(temporary, path, true);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }

    private static MemoryStream? Open(string path)
    {
        try
        {
            return new MemoryStream(File.ReadAllBytes(path));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private string PathOf(Guid albumID)
    {
        return Path.Combine(_albumFolder, $"{albumID}{PictureExtension}");
    }

    private string SmallPathOf(Guid albumID)
    {
        return Path.Combine(_albumFolder, $"{albumID}{SmallSuffix}{PictureExtension}");
    }
}
