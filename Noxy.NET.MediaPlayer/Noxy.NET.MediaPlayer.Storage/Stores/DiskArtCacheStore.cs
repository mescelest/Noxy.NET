using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Storage.Stores;

public class DiskArtCacheStore(string folderBase, string folderName = StorageConstants.ArtCacheFolderName) : IArtCacheStore
{
    private const string PictureExtension = ".jpg";
    private const string TemporaryExtension = ".tmp";
    private const char VersionSeparator = '.';
    private const string SmallSuffix = ".small";

    private readonly string _folderArt = Path.Combine(Path.GetFullPath(folderBase), folderName);

    public async Task<byte[]?> Get(Guid albumID, DateTime version, ArtResolutionEnum resolution)
    {
        string path = PathOf(albumID, version, resolution);

        return File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
    }

    // The version is in the file name, so a copy of another version is never mistaken for this one. Written to a temporary name and moved, so a copy is never half written.
    public async Task Save(Guid albumID, DateTime version, ArtResolutionEnum resolution, byte[] bytes)
    {
        Directory.CreateDirectory(_folderArt);
        string path = PathOf(albumID, version, resolution);
        string temporary = Path.Combine(_folderArt, $"{Guid.CreateVersion7()}{TemporaryExtension}");

        try
        {
            await File.WriteAllBytesAsync(temporary, bytes);
            File.Move(temporary, path, true);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }

        foreach (string other in FindPathList(albumID).Where(x => IsResolution(x, resolution) && !string.Equals(x, path, StringComparison.Ordinal))) File.Delete(other);
    }

    public Task Delete(Guid albumID)
    {
        foreach (string path in FindPathList(albumID)) File.Delete(path);

        return Task.CompletedTask;
    }

    public Task Clear()
    {
        if (!Directory.Exists(_folderArt)) return Task.CompletedTask;

        // Only what this store wrote: a file in the folder that is not a picture or its temporary copy is not ours.
        foreach (string path in Directory.EnumerateFiles(_folderArt).Where(x => x.EndsWith(PictureExtension, StringComparison.Ordinal) || x.EndsWith(TemporaryExtension, StringComparison.Ordinal))) File.Delete(path);

        return Task.CompletedTask;
    }

    // The ID is a GUID and the version a number, so a path built from them can never leave the folder.
    private string PathOf(Guid albumID, DateTime version, ArtResolutionEnum resolution)
    {
        string suffix = resolution == ArtResolutionEnum.Small ? SmallSuffix : string.Empty;

        return Path.Combine(_folderArt, $"{albumID}{VersionSeparator}{version.ToUniversalTime().Ticks}{suffix}{PictureExtension}");
    }

    private static bool IsResolution(string path, ArtResolutionEnum resolution)
    {
        bool isSmall = path.EndsWith($"{SmallSuffix}{PictureExtension}", StringComparison.Ordinal);

        return isSmall == (resolution == ArtResolutionEnum.Small);
    }

    private List<string> FindPathList(Guid albumID)
    {
        return Directory.Exists(_folderArt)
            ? [.. Directory.EnumerateFiles(_folderArt, $"{albumID}{VersionSeparator}*{PictureExtension}")]
            : [];
    }
}
