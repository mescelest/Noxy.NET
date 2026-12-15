using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.API;
using Noxy.NET.MediaPlayer.API.Authorization;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.API.Providers;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Domain.Enums;

#pragma warning disable IDE0130, S1200
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public void AddApiRateLimiting()
        {
            services.AddOptions<ConfigRateLimitAuth>().BindConfiguration(ConfigRateLimitAuth.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.AddOptions<ConfigRateLimitUpload>().BindConfiguration(ConfigRateLimitUpload.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.AddOptions<ConfigRateLimitDownload>().BindConfiguration(ConfigRateLimitDownload.SectionName).ValidateDataAnnotations().ValidateOnStart();

            services.AddRateLimiter(options =>
            {
                options.AddSlidingWindowPolicy<ConfigRateLimitAuth>(ApiConstants.RateLimitPolicyAuth);
                options.AddSlidingWindowPolicy<ConfigRateLimitUpload>(ApiConstants.RateLimitPolicyUpload);
                options.AddSlidingWindowPolicy<ConfigRateLimitDownload>(ApiConstants.RateLimitPolicyDownload);

                options.RejectWithRetryAfter((provider, policy) => policy switch
                {
                    ApiConstants.RateLimitPolicyUpload => provider.GetRequiredService<IOptions<ConfigRateLimitUpload>>().Value,
                    ApiConstants.RateLimitPolicyDownload => provider.GetRequiredService<IOptions<ConfigRateLimitDownload>>().Value,
                    _ => provider.GetRequiredService<IOptions<ConfigRateLimitAuth>>().Value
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
            services.AddAccountAuthentication();

            // The right policies are checked against the database on every request (see RightAuthorizationHandler), never against the token.
            services.AddSingleton<IAuthorizationHandler, RightAuthorizationHandler>();
            services.AddAuthorizationBuilder()
                .AddPolicy(PolicyNames.ManageInvites, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageInvites)))
                .AddPolicy(PolicyNames.ManageUsers, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageUsers)))
                .AddPolicy(PolicyNames.ManageRoles, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageRoles)))
                .AddPolicy(PolicyNames.RemoveUsers, policy => policy.AddRequirements(new RightRequirement(RightEnum.RemoveUsers)))
                .AddPolicy(PolicyNames.ManageUsersOrRemoveUsers, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageUsers | RightEnum.RemoveUsers)))
                .AddPolicy(PolicyNames.ManageUsersOrManageRoles, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageUsers | RightEnum.ManageRoles)))
                .AddPolicy(PolicyNames.Administrator, policy => policy.AddRequirements(new AdministratorRequirement()));
        }
    }
}
