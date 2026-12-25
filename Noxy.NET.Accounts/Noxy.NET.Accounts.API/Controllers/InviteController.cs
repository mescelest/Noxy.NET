using Microsoft.AspNetCore.Mvc;

namespace Noxy.NET.Accounts.API.Controllers;

[Route("apps/{app}/Invites")]
[ApiController]
public class InviteController(InviteService serviceInvite) : UserControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ResponseInvite>>> List(string app, CancellationToken cancellationToken)
    {
        return await serviceInvite.List(app, UserID, cancellationToken);
    }

    [HttpGet("Options")]
    public async Task<ActionResult<ResponseInviteOptions>> Options(string app, CancellationToken cancellationToken)
    {
        return await serviceInvite.Options(app, UserID, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<ResponseInviteCreated>> Create(string app, RequestInviteCreate request, CancellationToken cancellationToken)
    {
        return await serviceInvite.Create(app, UserID, request, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Revoke(string app, Guid id, CancellationToken cancellationToken)
    {
        await serviceInvite.Revoke(app, UserID, id, cancellationToken);

        return NoContent();
    }
}
