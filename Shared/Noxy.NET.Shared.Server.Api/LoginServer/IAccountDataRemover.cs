namespace Noxy.NET.Shared.Server.LoginServer;

/// <summary>Deletes what a service holds about one person. It returns only when that is done; anything else throws.</summary>
public interface IAccountDataRemover
{
    Task Remove(Guid userID, CancellationToken cancellationToken = default);
}
