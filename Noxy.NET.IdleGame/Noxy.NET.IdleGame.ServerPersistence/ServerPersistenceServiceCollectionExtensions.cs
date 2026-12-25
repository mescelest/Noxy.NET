using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Noxy.NET.IdleGame.ServerPersistence;

public static class ServerPersistenceServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public void AddServerPersistence(Action<IServiceProvider, DbContextOptionsBuilder> options)
        {
            services.AddDbContextFactory<ServerDataContext>(options);
        }
    }
}
