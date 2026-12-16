namespace Noxy.NET.Shared.Server.Interfaces;

public interface IAccountStatus
{
    // False for an account that is gone or removed, whose access token may still be valid.
    Task<bool> IsActive(Guid userID, CancellationToken cancellationToken = default);
}
