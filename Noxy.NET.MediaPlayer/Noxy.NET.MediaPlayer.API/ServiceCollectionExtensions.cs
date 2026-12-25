using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.API;
using Noxy.NET.MediaPlayer.API.Authorization;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.API.Hubs;
using Noxy.NET.MediaPlayer.API.Providers;
using Noxy.NET.MediaPlayer.API.Services;
using Noxy.NET.MediaPlayer.Application.Configurations;

#pragma warning disable IDE0130, S1200
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public void AddApiRateLimiting()
        {
            services.AddOptions<ConfigRateLimitUpload>().BindConfiguration(ConfigRateLimitUpload.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.AddOptions<ConfigRateLimitDownload>().BindConfiguration(ConfigRateLimitDownload.SectionName).ValidateDataAnnotations().ValidateOnStart();

            services.AddRateLimiter(options =>
            {
                options.AddSlidingWindowPolicy<ConfigRateLimitUpload>(ApiConstants.RateLimitPolicyUpload);
                options.AddSlidingWindowPolicy<ConfigRateLimitDownload>(ApiConstants.RateLimitPolicyDownload);

                options.RejectWithRetryAfter((provider, policy) => policy switch
                {
                    ApiConstants.RateLimitPolicyUpload => provider.GetRequiredService<IOptions<ConfigRateLimitUpload>>().Value,
                    ApiConstants.RateLimitPolicyDownload => provider.GetRequiredService<IOptions<ConfigRateLimitDownload>>().Value,
                    _ => provider.GetRequiredService<IOptions<ConfigRateLimitDownload>>().Value
                });
            });
        }

        public void AddApiSignalR()
        {
            services.AddSignalR();
            services.AddSingleton<IUserIdProvider, SubUserIdProvider>();

            // A queue of thousands of items is one message, well over SignalR's 32 KB default.
            services.AddOptions<HubOptions>().Configure<IOptions<ConfigRemote>>((hubOptions, configRemote) => hubOptions.MaximumReceiveMessageSize = configRemote.Value.MaxHubMessageBytes);
        }

        public void AddApiResponseCompression()
        {
            // The library list holds no secrets and does not echo anything the caller sent, so compressing it over HTTPS is safe.
            services.AddResponseCompression(options => options.EnableForHttps = true);
        }

        public void AddApiAuthentication()
        {
            services.AddLoginServerAuthentication();
            services.AddSingleton<IPersonStore, PersonStore>();
            services.AddSingleton<IAccountDataRemover, LibraryDataRemover>();
            services.AddSingleton<HubAccessWatcher>();
            services.AddHostedService(provider => provider.GetRequiredService<HubAccessWatcher>());
            services.AddAuthorizationBuilder().AddPolicy(PolicyNames.Administrator, policy => policy.RequireLoginServerAdministrator());
        }
    }
}
