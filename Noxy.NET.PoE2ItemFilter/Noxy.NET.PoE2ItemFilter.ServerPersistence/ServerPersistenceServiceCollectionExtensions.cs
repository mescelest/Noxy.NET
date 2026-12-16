using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public static class ServerPersistenceServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public void AddServerPersistence(Action<IServiceProvider, DbContextOptionsBuilder> options)
        {
            services.AddDbContextFactory<ServerDataContext>(options);
            services.AddSingleton<IAccountUnitOfWorkFactory, AccountUnitOfWorkFactory>();
            services.AddSingleton<IAccountStatus, ServerAccountStatus>();
            services.AddSingleton<ServerRegistrationPolicy>();
            services.AddSingleton<IRegistrationPolicy>(provider => provider.GetRequiredService<ServerRegistrationPolicy>());
            services.AddSingleton<IServerLibraryStore, ServerLibraryStore>();
            services.AddSingleton<IPublicationStore, ServerPublicationStore>();
        }
    }
}
