using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Application.Requests.Authentication;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;

namespace Noxy.NET.MediaPlayer.API.Controllers;

[AllowAnonymous]
[EnableRateLimiting(ApiConstants.RateLimitPolicyAuth)]
[Route("[controller]")]
[ApiController]
public class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("SignUp")]
    public async Task<ActionResult<ResponseAuthentication>> SignUp(RequestSignUp request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(), cancellationToken);
    }

    [HttpPost("SignIn")]
    public async Task<ActionResult<ResponseAuthentication>> SignIn(RequestSignIn request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(), cancellationToken);
    }

    [HttpPost("Google")]
    public async Task<ActionResult<ResponseAuthentication>> SignInWithGoogle(RequestSignInGoogle request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(), cancellationToken);
    }

    // The app asks this of every address typed in its server field, so it is not under the Auth rate limit, which sign-in attempts would then run into.
    [HttpGet("Status")]
    [DisableRateLimiting]
    public ActionResult<ResponseServerStatus> GetStatus()
    {
        return new ResponseServerStatus { Name = ResponseServerStatus.Identity };
    }

    // The sign-up screen needs to know whether to ask for an invite code, before anyone is signed in.
    [HttpGet("RegistrationMode")]
    public async Task<ActionResult<ResponseRegistrationMode>> GetRegistrationMode(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryRegistrationMode(), cancellationToken);
    }

    [HttpPost("Refresh")]
    public async Task<ActionResult<ResponseAuthentication>> Refresh(RequestRefresh request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(), cancellationToken);
    }
}
