using Noxy.NET.Shared.Server.Persistence;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public sealed class AccountUnitOfWork(ServerDataContext context) : IAccountUnitOfWork
{
    public ServerDataContext Context => context;

    public IAuthenticationRepository Authentication { get; } = new AuthenticationRepository(context);

    public IInviteRepository Invites { get; } = new InviteRepository(context);

    public async Task Commit(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        return context.DisposeAsync();
    }
}
