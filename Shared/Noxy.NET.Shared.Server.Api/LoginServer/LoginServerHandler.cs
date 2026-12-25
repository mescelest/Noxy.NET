using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Shared.Server.LoginServer;

/// <summary>The bearer token is whatever the login server says it is: the service reads nothing from it itself.</summary>
public class LoginServerHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, TokenChecker checker)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "LoginServer";

    private const string Unreachable = "LoginServer.Unreachable";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out AuthenticationHeaderValue? header) ||
            !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(header.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        ResponseTokenCheck? check = await checker.Check(header.Parameter, Context.RequestAborted);
        if (check is null)
        {
            Context.Items[Unreachable] = true;

            return AuthenticateResult.Fail("The login server cannot be reached.");
        }

        if (!check.IsValid) return AuthenticateResult.Fail("The token is not valid.");

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, check.UserID.ToString()),
            new(JwtRegisteredClaimNames.Email, check.Email),
            new(LoginServerClaims.Rights, check.Rights.ToString())
        ];
        if (check.HasAccess) claims.Add(new(LoginServerClaims.Access, "true"));
        if (check.IsAdministrator) claims.Add(new(LoginServerClaims.Administrator, "true"));

        return AuthenticateResult.Success(new(new(new ClaimsIdentity(claims, SchemeName)), SchemeName));
    }

    // Not 401 while the login server is away: the app would take that as a sign-in that has ended.
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        if (!Context.Items.ContainsKey(Unreachable)) return base.HandleChallengeAsync(properties);

        return Problem(StatusCodes.Status503ServiceUnavailable, "The login server cannot be reached.", null);
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        return Context.User.HasClaim(x => x.Type == LoginServerClaims.Access)
            ? base.HandleForbiddenAsync(properties)
            : Problem(StatusCodes.Status403Forbidden, "You have no access to this app.", AccountApiConstants.ErrorCodeNoAccess);
    }

    private Task Problem(int status, string title, string? code)
    {
        Response.StatusCode = status;
        ProblemDetails problem = new() { Status = status, Title = title };
        if (code is not null) problem.Extensions["code"] = code;

        return Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
