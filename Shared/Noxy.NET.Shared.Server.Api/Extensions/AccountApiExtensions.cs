using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
