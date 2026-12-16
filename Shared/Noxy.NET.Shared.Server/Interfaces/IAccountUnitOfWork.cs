namespace Noxy.NET.Shared.Server.Interfaces;

/// <summary>What the account handlers need of a host's unit of work.</summary>
public interface IAccountUnitOfWork : IAsyncDisposable
{
    IAuthenticationRepository Authentication { get; }
    IInviteRepository Invites { get; }

    Task Commit(CancellationToken cancellationToken = default);
}
