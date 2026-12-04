using Noxy.NET.MediaPlayer.Application.Models.Authentication;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IRightsService
{
    // The rights of the user now, from the database and the config; never from a token. Nothing for an unknown or removed user.
    Task<UserRights> Get(Guid userID, CancellationToken cancellationToken = default);

    // True only for a user that exists and is active.
    Task<bool> IsActive(Guid userID, CancellationToken cancellationToken = default);
}
