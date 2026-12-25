using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Shared.Server.Extensions;

public static class LoginServerExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Bearer tokens checked with the login server, and a signed-in person with a role for every endpoint that does not say otherwise.
        ///     The host registers IAccountDataRemover, and IPersonStore if its data points at people.
        /// </summary>
        public void AddLoginServerAuthentication()
        {
            services.AddOptions<ConfigLoginServer>().BindConfiguration(ConfigLoginServer.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.TryAddSingleton(TimeProvider.System);
            // A redirect is not an answer: following one would hand the secret and the token on.
            services.AddHttpClient(TokenChecker.ClientName, client => client.Timeout = TimeSpan.FromSeconds(10))
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            services.AddSingleton<TokenChecker>();
            services.AddAuthentication(LoginServerHandler.SchemeName).AddScheme<AuthenticationSchemeOptions, LoginServerHandler>(LoginServerHandler.SchemeName, null);

            AuthorizationPolicy policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireClaim(LoginServerClaims.Access).Build();
            services.AddAuthorizationBuilder().SetDefaultPolicy(policy).SetFallbackPolicy(policy);
        }
    }

    extension(AuthorizationPolicyBuilder policy)
    {
        public AuthorizationPolicyBuilder RequireLoginServerAdministrator()
        {
            return policy.RequireAuthenticatedUser().RequireClaim(LoginServerClaims.Access).RequireClaim(LoginServerClaims.Administrator);
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        /// <summary>What an app asks of an address typed in its server field, and what the login server calls to have data deleted.</summary>
        public void MapLoginServerEndpoints(string serverName)
        {
            endpoints.MapGet("/Auth/Status", (IOptions<ConfigLoginServer> config) =>
                    new ResponseServerStatus { Name = serverName, AccountsAddress = (config.Value.PublicAddress ?? config.Value.Address).TrimEnd('/') })
                .AllowAnonymous();

            endpoints.MapDelete("/AccountData/{userID:guid}", async (Guid userID, HttpRequest request, IOptions<ConfigLoginServer> config, IAccountDataRemover remover, CancellationToken cancellationToken) =>
                {
                    if (!Matches(config.Value.Secret, request.Headers[AccountApiConstants.HeaderAppSecret].ToString())) return Results.Unauthorized();

                    await remover.Remove(userID, cancellationToken);

                    return Results.NoContent();
                })
                .AllowAnonymous();
        }
    }

    private static bool Matches(string expected, string given)
    {
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(given));
    }
}
