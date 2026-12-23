using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.IdleGame.ServerPersistence;

public class AccountUnitOfWorkFactory(IDbContextFactory<ServerDataContext> contextFactory) : IAccountUnitOfWorkFactory
{
    public IAccountUnitOfWork Create()
    {
        return new AccountUnitOfWork(contextFactory.CreateDbContext());
    }
}
