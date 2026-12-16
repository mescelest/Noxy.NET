using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.MediaPlayer.Persistence.Interfaces.Mappers;
using Noxy.NET.MediaPlayer.Persistence.Mappers;
using Noxy.NET.MediaPlayer.Persistence.Services;
using Noxy.NET.Shared.Server.Interfaces;

#pragma warning disable IDE0130, S1200
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddPersistence(Action<IServiceProvider, DbContextOptionsBuilder> options)
        {
            services.AddDbContextFactory<DataContext>(options);
            services.AddSingleton<IEntityToTableMapper, EntityToTableMapper>();
            services.AddSingleton<ITableToEntityMapper, TableToEntityMapper>();
            services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
            services.AddSingleton<IAccountUnitOfWorkFactory>(provider => provider.GetRequiredService<IUnitOfWorkFactory>());
            services.AddSingleton<IFileStorageService, FileStorageService>();
            services.AddSingleton<IArtStorageService, ArtStorageService>();
            services.AddSingleton<IUserDataRemovalService, UserDataRemovalService>();

            return services;
        }
    }
}
