using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Persistence.Services;

public class UserDataRemovalService(IDbContextFactory<DataContext> contextFactory, IFileStorageService storageFile, IArtStorageService storageArt) : IUserDataRemovalService
{
    public async Task Remove(Guid userID, CancellationToken cancellationToken = default)
    {
        await using DataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Files first: when this stops halfway, the rows still say what is left to delete.
        List<string> libraryFileList = await context.MediaFile.Where(x => x.UserID == userID).Select(x => x.FilePath).ToListAsync(cancellationToken);
        List<string> stagedFileList = await context.MediaUploadJob.Where(x => x.UserID == userID).Select(x => x.StagedFileName).ToListAsync(cancellationToken);
        List<Guid> albumIDList = await context.Album.Where(x => x.UserID == userID).Select(x => x.ID).ToListAsync(cancellationToken);

        List<Guid> playlistIDList = await context.Playlist.Where(x => x.UserID == userID).Select(x => x.ID).ToListAsync(cancellationToken);

        foreach (string fileName in libraryFileList) storageFile.Delete(fileName);
        foreach (string fileName in stagedFileList) storageFile.DeleteStaged(fileName);
        foreach (Guid albumID in albumIDList) storageArt.DeleteArt(albumID);
        foreach (Guid playlistID in playlistIDList) storageArt.DeleteArt(playlistID);

        // Every table below the user cascades to its children (entries, links, metadata), so one delete per owned table is enough.
        await context.Playlist.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.MediaUploadJob.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.MediaFile.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.Lyrics.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.Album.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.Artist.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.Genre.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        // The settings are one type spread over several tables, which a bulk delete cannot reach. A user has a handful.
        context.UserSetting.RemoveRange(await context.UserSetting.Where(x => x.UserID == userID).ToListAsync(cancellationToken));
        await context.SaveChangesAsync(cancellationToken);
        await context.User.Where(x => x.ID == userID).ExecuteDeleteAsync(cancellationToken);
    }
}
