using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.API.Services;

/// <summary>What the login server asks for when an account is deleted: what a hard removal took away.</summary>
public class LibraryDataRemover(IUserDataRemovalService serviceDataRemoval) : IAccountDataRemover
{
    public Task Remove(Guid userID, CancellationToken cancellationToken = default)
    {
        return serviceDataRemoval.Remove(userID, cancellationToken);
    }
}
