using Microsoft.Extensions.DependencyInjection.Extensions;
using Noxy.NET.Shared.Client;

#pragma warning disable IDE0130
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class SharedClientServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        // The app still has to register ClientIdentity, ClientKeys, IKeyValueStore, ISecretStore and IGoogleSignInService.
        public IServiceCollection AddSharedClient()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<IServerAddressStorage, ServerAddressStorage>();
            services.TryAddSingleton<ISessionStorage, SessionStorage>();
            services.AddHttpClient<IAuthApiClient, AuthApiClient>(client => client.Timeout = TimeSpan.FromSeconds(ClientConstants.HttpTimeoutSeconds));
            services.AddSingleton<ISessionService, SessionService>();
            services.AddHttpClient<IAccessService, AccessService>(client => client.Timeout = TimeSpan.FromSeconds(ClientConstants.HttpTimeoutSeconds));
            services.AddSingleton<ServerAddressCheck>();

            return services;
        }
    }
}
