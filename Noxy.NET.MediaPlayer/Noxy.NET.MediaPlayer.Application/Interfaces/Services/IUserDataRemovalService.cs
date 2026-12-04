namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IUserDataRemovalService
{
    // Deletes everything the user owns: the files on disk first, then the rows. The account row, its login ids and the invites stay. Safe to run again after a failure halfway: what is already gone is left alone.
    Task Remove(Guid userID, CancellationToken cancellationToken = default);
}
