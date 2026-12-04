using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeUserDataRemovalService : IUserDataRemovalService
{
    public List<Guid> RemovedList { get; } = [];

    // Users whose removal throws.
    public HashSet<Guid> FailSet { get; } = [];

    // How many calls still fail; a retry then succeeds.
    public int FailCount { get; set; }

    public Task Remove(Guid userID, CancellationToken cancellationToken = default)
    {
        if (FailSet.Contains(userID) || FailCount > 0)
        {
            if (FailCount > 0) FailCount--;
            throw new IOException("The deletion failed.");
        }

        RemovedList.Add(userID);
        return Task.CompletedTask;
    }
}
