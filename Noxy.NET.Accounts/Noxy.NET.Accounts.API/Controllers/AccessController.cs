using Microsoft.AspNetCore.Mvc;

namespace Noxy.NET.Accounts.API.Controllers;

[Route("apps/{app}/Access")]
[ApiController]
public class AccessController(AccessService serviceAccess, RequestService serviceRequest, InviteService serviceInvite) : UserControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResponseAccess>> Get(string app, CancellationToken cancellationToken)
    {
        return await serviceAccess.Resolve(UserID, app, cancellationToken);
    }

    [HttpPost("Request")]
    public async Task<IActionResult> RequestAccess(string app, CancellationToken cancellationToken)
    {
        await serviceRequest.Create(app, UserID, cancellationToken);

        return NoContent();
    }

    [HttpPost("Redeem")]
    public async Task<IActionResult> Redeem(string app, RequestRedeemCode request, CancellationToken cancellationToken)
    {
        await serviceInvite.Redeem(app, UserID, request.Code, cancellationToken);

        return NoContent();
    }
}
