namespace Noxy.NET.Shared.Server.LoginServer;

/// <summary>A service whose data points at people keeps a row for each: ID and email, no more.</summary>
public interface IPersonStore
{
    Task Remember(Guid userID, string email, CancellationToken cancellationToken = default);
}
