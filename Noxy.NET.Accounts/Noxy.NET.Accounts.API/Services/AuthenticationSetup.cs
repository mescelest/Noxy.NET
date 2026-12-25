using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Noxy.NET.Accounts.API.Services;

public static class AuthenticationSetup
{
    extension(IServiceCollection services)
    {
        /// <summary>Bearer tokens that count only on the routes of the app they are for, and a signed-in user for every endpoint that does not say otherwise.</summary>
        public void AddAppAuthentication()
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<ConfigJwt>, AppCatalog>((bearer, jwt, catalog) =>
                {
                    bearer.MapInboundClaims = false; // keep claim names as issued ("sub", "email")
                    bearer.TokenValidationParameters = TokenIssuer.Validation(jwt.Value);
                    bearer.TokenValidationParameters.ValidAudiences = catalog.All.Select(x => x.Key).ToList();
                    bearer.Events = new()
                    {
                        OnTokenValidated = async context =>
                        {
                            ClaimsPrincipal? principal = context.Principal;
                            if (!Guid.TryParse(principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid userID) ||
                                principal.FindFirstValue(JwtRegisteredClaimNames.Aud) != context.HttpContext.Request.RouteValues["app"] as string)
                            {
                                context.Fail("The token is not for this app.");
                                return;
                            }

                            // A ban or a deletion works at once, even while the access token is still valid.
                            IDbContextFactory<AccountsContext> factory = context.HttpContext.RequestServices.GetRequiredService<IDbContextFactory<AccountsContext>>();
                            await using AccountsContext database = await factory.CreateDbContextAsync(context.HttpContext.RequestAborted);
                            if (!await database.User.AnyAsync(x => x.ID == userID && !x.IsBanned, context.HttpContext.RequestAborted))
                            {
                                context.Fail("The account is not active.");
                            }
                        }
                    };
                });

            services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        }
    }
}
