using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Noxy.NET.Accounts.API.Controllers;

[AllowAnonymous]
[EnableRateLimiting(AccountApiConstants.RateLimitPolicyAuth)]
[Route("apps/{app}/Auth")]
[ApiController]
public class AuthController(SignInService serviceSignIn, IDbContextFactory<AccountsContext> factory, MembershipService serviceMembership, AccountServerIdentity identity) : ControllerBase
{
    [HttpPost("SignUp")]
    public async Task<ActionResult<ResponseAuthentication>> SignUp(string app, RequestSignUp request, CancellationToken cancellationToken)
    {
        return await serviceSignIn.SignUp(app, request, cancellationToken);
    }

    [HttpPost("SignIn")]
    public async Task<ActionResult<ResponseAuthentication>> SignIn(string app, RequestSignIn request, CancellationToken cancellationToken)
    {
        return await serviceSignIn.SignIn(app, request, cancellationToken);
    }

    [HttpPost("Google")]
    public async Task<ActionResult<ResponseAuthentication>> SignInWithGoogle(string app, RequestSignInGoogle request, CancellationToken cancellationToken)
    {
        return await serviceSignIn.SignInWithGoogle(app, request, cancellationToken);
    }

    [HttpPost("Refresh")]
    public async Task<ActionResult<ResponseAuthentication>> Refresh(string app, RequestRefresh request, CancellationToken cancellationToken)
    {
        return await serviceSignIn.Refresh(app, request, cancellationToken);
    }

    [HttpPost("SignOut")]
    public async Task<IActionResult> SignOut(string app, RequestRefresh request, CancellationToken cancellationToken)
    {
        await serviceSignIn.SignOut(app, request, cancellationToken);

        return NoContent();
    }

    // An app asks this of every address typed in its server field, so it is not under the rate limit.
    [HttpGet("Status")]
    [DisableRateLimiting]
    public ActionResult<ResponseServerStatus> GetStatus()
    {
        return new ResponseServerStatus { Name = identity.Name };
    }

    // The sign-up screen needs to know whether to ask for an invite code, before anyone is signed in.
    [HttpGet("RegistrationMode")]
    public async Task<ActionResult<ResponseRegistrationMode>> GetRegistrationMode(string app, CancellationToken cancellationToken)
    {
        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableApp row = await context.App.SingleAsync(x => x.Key == app, cancellationToken);

        return new ResponseRegistrationMode { Mode = serviceMembership.ModeOf(row) };
    }
}
