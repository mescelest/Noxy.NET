using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Noxy.NET.Shared.Server.Extensions;

public static class AccountApiExtensions
{
    private const string UnknownClient = "unknown";

    extension(IServiceCollection services)
    {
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

        /// <summary>
        ///     Bearer tokens, and a signed-in user for every endpoint that does not say otherwise. The host registers IAccountStatus.
        /// </summary>
        public void AddAccountAuthentication()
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

                    // The token comes in the Authorization header only, also for a hub: the .NET SignalR client sends it there for a WebSocket too. A browser cannot set that header on a WebSocket, so a browser client needs its own way in (a one-time ticket) before one is built; a token in a URL would end up in proxy logs.
                    bearer.Events = new()
                    {
                        // Every endpoint identifies the user by this claim, so a token without a user ID in it is no token at all.
                        OnTokenValidated = async context =>
                        {
                            if (!Guid.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid userID))
                            {
                                context.Fail("The token has no valid sub claim.");
                                return;
                            }

                            // A removed account stops working at once, even while its access token is still valid.
                            IAccountStatus status = context.HttpContext.RequestServices.GetRequiredService<IAccountStatus>();
                            if (!await status.IsActive(userID, context.HttpContext.RequestAborted))
                            {
                                context.Fail("The account is not active.");
                            }
                        }
                    };
                });

            // Secure by default: any endpoint without its own authorization metadata requires a signed-in user, and a user is a sub claim that holds a user ID. The bearer validation already rejects a token without one; this keeps it true for any other way a principal could be built.
            services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireAssertion(context => Guid.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out _)).Build());
        }
    }

    extension(RateLimiterOptions options)
    {
        /// <summary>A sliding window per client address.</summary>
        public void AddSlidingWindowPolicy<TConfig>(string policyName) where TConfig : ConfigRateLimit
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

        /// <summary>A 429 with Retry-After; the host says which limit the refused endpoint is under.</summary>
        public void RejectWithRetryAfter(Func<IServiceProvider, string?, ConfigRateLimit> limitOf)
        {
            options.OnRejected = async (context, cancellationToken) =>
            {
                HttpResponse response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;

                // The sliding window can't say when a permit frees up, so give the full window: always safe, sometimes pessimistic.
                string? policy = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
                ConfigRateLimit settings = limitOf(context.HttpContext.RequestServices, policy);
                response.Headers.RetryAfter = settings.WindowSeconds.ToString(CultureInfo.InvariantCulture);

                await response.WriteAsJsonAsync(new ProblemDetails { Status = response.StatusCode, Title = "Too many requests." }, cancellationToken);
            };
        }
    }
}
