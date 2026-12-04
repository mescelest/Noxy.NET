using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeRightsService : IRightsService
{
    public Dictionary<Guid, UserRights> RightsMap { get; } = [];
    public HashSet<Guid> InactiveSet { get; } = [];

    public Task<UserRights> Get(Guid userID, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(RightsMap.GetValueOrDefault(userID, UserRights.None));
    }

    public Task<bool> IsActive(Guid userID, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(!InactiveSet.Contains(userID));
    }
}
