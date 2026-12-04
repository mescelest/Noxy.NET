using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Noxy.NET.MediaPlayer.API;
using Noxy.NET.MediaPlayer.API.Authorization;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.API.Providers;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Enums;

#pragma warning disable IDE0130, S1200
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    private const string UnknownClient = "unknown";

    extension(IServiceCollection services)
    {
        public void AddApiCors()
        {
            services.AddOptions<ConfigCors>().BindConfiguration(ConfigCors.SectionName).ValidateDataAnnotations().ValidateOnStart();

            services.AddCors();
            services.AddOptions<CorsOptions>().Configure<IOptions<ConfigCors>>((cors, settings) =>
                cors.AddPolicy(ApiConstants.CorsPolicyName, policy => policy
                    .WithOrigins(settings.Value.OriginList)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .WithExposedHeaders(HeaderNames.ETag, HeaderNames.ContentRange, HeaderNames.AcceptRanges, HeaderNames.ContentDisposition)
                )
            );
        }

        // Only the proxies that are listed may say who the client is, so the rate limits count the real address behind them. With none listed the headers are not used (see UseApiForwardedHeaders).
        public void AddApiForwardedHeaders()
        {
            services.AddOptions<ConfigForwardedHeaders>().BindConfiguration(ConfigForwardedHeaders.SectionName).ValidateOnStart();
            services.AddOptions<ForwardedHeadersOptions>().Configure<IOptions<ConfigForwardedHeaders>>((forwarded, settings) =>
            {
                forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

                // The default trusts any loopback address: only the proxies named in the settings count.
                forwarded.KnownIPNetworks.Clear();
                forwarded.KnownProxies.Clear();
                foreach (string proxy in settings.Value.KnownProxyList) forwarded.KnownProxies.Add(IPAddress.Parse(proxy));
            });
        }

        public void AddApiRateLimiting()
        {
            services.AddOptions<ConfigRateLimitAuth>().BindConfiguration(ConfigRateLimitAuth.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.AddOptions<ConfigRateLimitUpload>().BindConfiguration(ConfigRateLimitUpload.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.AddOptions<ConfigRateLimitDownload>().BindConfiguration(ConfigRateLimitDownload.SectionName).ValidateDataAnnotations().ValidateOnStart();

            services.AddRateLimiter(options =>
            {
                AddSlidingWindowPolicy<ConfigRateLimitAuth>(options, ApiConstants.RateLimitPolicyAuth);
                AddSlidingWindowPolicy<ConfigRateLimitUpload>(options, ApiConstants.RateLimitPolicyUpload);
                AddSlidingWindowPolicy<ConfigRateLimitDownload>(options, ApiConstants.RateLimitPolicyDownload);

                options.OnRejected = async (context, cancellationToken) =>
                {
                    HttpResponse response = context.HttpContext.Response;
                    response.StatusCode = StatusCodes.Status429TooManyRequests;

                    // The sliding window can't say when a permit frees up, so give the full window: always safe, sometimes pessimistic.
                    string? policy = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
                    IServiceProvider services = context.HttpContext.RequestServices;
                    ConfigRateLimit settings = policy switch
                    {
                        ApiConstants.RateLimitPolicyUpload => services.GetRequiredService<IOptions<ConfigRateLimitUpload>>().Value,
                        ApiConstants.RateLimitPolicyDownload => services.GetRequiredService<IOptions<ConfigRateLimitDownload>>().Value,
                        _ => services.GetRequiredService<IOptions<ConfigRateLimitAuth>>().Value
                    };
                    response.Headers.RetryAfter = settings.WindowSeconds.ToString(CultureInfo.InvariantCulture);

                    await response.WriteAsJsonAsync(new ProblemDetails { Status = response.StatusCode, Title = "Too many requests." }, cancellationToken);
                };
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
            // Validation uses the same ConfigJwt that TokenService signs with, so the two can't drift apart.
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<ConfigJwt>>((bearer, jwt) =>
                {
                    bearer.MapInboundClaims = false; // keep claim names as issued ("sub", "email")
                    bearer.TokenValidationParameters = new()
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwt.Value.Issuer,
                        ValidAudience = jwt.Value.Audience,
                        IssuerSigningKey = jwt.Value.CreateSigningKey(),
                        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                        ClockSkew = TimeSpan.FromSeconds(30)
                    };

                    // The token comes in the Authorization header only, also for the hub: the .NET SignalR client sends it there for a WebSocket too. A browser cannot set that header on a WebSocket, so a browser client needs its own way in (a one-time ticket) before one is built; a token in a URL would end up in proxy logs.
                    bearer.Events = new()
                    {
                        // Every endpoint and the hub identify the user by this claim, so a token without a user ID in it is no token at all.
                        OnTokenValidated = async context =>
                        {
                            if (!Guid.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid userID))
                            {
                                context.Fail("The token has no valid sub claim.");
                                return;
                            }

                            // A removed account stops working at once, even while its access token is still valid.
                            IRightsService serviceRights = context.HttpContext.RequestServices.GetRequiredService<IRightsService>();
                            if (!await serviceRights.IsActive(userID, context.HttpContext.RequestAborted))
                            {
                                context.Fail("The account is not active.");
                            }
                        }
                    };
                });

            // Secure by default: any endpoint without its own authorization metadata requires a signed-in user, and a user is a sub claim that holds a user ID. The bearer validation already rejects a token without one; this keeps it true for any other way a principal could be built.
            // The right policies are checked against the database on every request (see RightAuthorizationHandler), never against the token.
            services.AddSingleton<IAuthorizationHandler, RightAuthorizationHandler>();
            services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireAssertion(context => Guid.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out _)).Build())
                .AddPolicy(PolicyNames.ManageInvites, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageInvites)))
                .AddPolicy(PolicyNames.ManageUsers, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageUsers)))
                .AddPolicy(PolicyNames.ManageRoles, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageRoles)))
                .AddPolicy(PolicyNames.RemoveUsers, policy => policy.AddRequirements(new RightRequirement(RightEnum.RemoveUsers)))
                .AddPolicy(PolicyNames.ManageUsersOrRemoveUsers, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageUsers | RightEnum.RemoveUsers)))
                .AddPolicy(PolicyNames.ManageUsersOrManageRoles, policy => policy.AddRequirements(new RightRequirement(RightEnum.ManageUsers | RightEnum.ManageRoles)))
                .AddPolicy(PolicyNames.SuperAdmin, policy => policy.AddRequirements(new SuperAdminRequirement()));
        }
    }

    private static void AddSlidingWindowPolicy<TConfig>(RateLimiterOptions options, string policyName) where TConfig : ConfigRateLimit
    {
        options.AddPolicy(policyName, context =>
        {
            TConfig settings = context.RequestServices.GetRequiredService<IOptions<TConfig>>().Value;

            return RateLimitPartition.GetSlidingWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? UnknownClient, _ => new()
            {
                PermitLimit = settings.PermitLimit,
                Window = settings.Window,
                SegmentsPerWindow = 6,
                QueueLimit = 0
            });
        });
    }
}
