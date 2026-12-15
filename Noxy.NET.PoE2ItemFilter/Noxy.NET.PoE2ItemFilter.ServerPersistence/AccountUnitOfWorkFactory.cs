using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public class AccountUnitOfWorkFactory(IDbContextFactory<ServerDataContext> contextFactory) : IAccountUnitOfWorkFactory
{
    public IAccountUnitOfWork Create()
    {
        return new AccountUnitOfWork(contextFactory.CreateDbContext());
    }
}
