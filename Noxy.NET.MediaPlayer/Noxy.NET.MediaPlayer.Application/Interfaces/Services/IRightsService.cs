using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IRightsService : IAccountStatus
{
    // The rights of the user now, from the database and the config; never from a token. Nothing for an unknown or removed user.
    Task<UserRights> Get(Guid userID, CancellationToken cancellationToken = default);
}
