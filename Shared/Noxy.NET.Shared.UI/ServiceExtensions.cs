using Microsoft.Extensions.DependencyInjection.Extensions;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.UI.Services;

#pragma warning disable IDE0130, S1200
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddNoxyNETUICommonServices()
        {
            return services.AddNoxyNETUIThemeService().AddNoxyNETUIToastService();
        }

        public IServiceCollection AddNoxyNETUIToastService()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<IToastService, ToastService>();
            return services;
        }

        public IServiceCollection AddNoxyNETUIThemeService()
        {
            services.AddScoped(typeof(IThemeService<>), typeof(ThemeService<>));
            return services;
        }
    }
}
