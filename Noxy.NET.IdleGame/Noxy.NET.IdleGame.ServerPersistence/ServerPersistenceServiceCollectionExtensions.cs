using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Noxy.NET.IdleGame.ServerPersistence;

public static class ServerPersistenceServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        // The host registers its own IRegistrationPolicy.
        public void AddServerPersistence(Action<IServiceProvider, DbContextOptionsBuilder> options)
        {
            services.AddDbContextFactory<ServerDataContext>(options);
            services.AddSingleton<IAccountUnitOfWorkFactory, AccountUnitOfWorkFactory>();
            services.AddSingleton<IAccountStatus, ServerAccountStatus>();
        }
    }
}
