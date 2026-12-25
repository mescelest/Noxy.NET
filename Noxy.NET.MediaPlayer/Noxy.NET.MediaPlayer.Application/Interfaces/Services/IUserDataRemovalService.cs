namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IUserDataRemovalService
{
    // Deletes everything the user owns: the files on disk first, then the rows. The person's own row goes last. Safe to run again after a failure halfway: what is already gone is left alone.
    Task Remove(Guid userID, CancellationToken cancellationToken = default);
}
