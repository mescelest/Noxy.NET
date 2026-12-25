using Microsoft.AspNetCore.Mvc;

namespace Noxy.NET.Accounts.API.Controllers;

[Route("apps/{app}")]
[ApiController]
public class UserController(MembershipService serviceMembership) : UserControllerBase
{
    [HttpGet("Users")]
    public async Task<ActionResult<List<ResponseAppUser>>> List(string app, CancellationToken cancellationToken)
    {
        return await serviceMembership.List(app, UserID, cancellationToken);
    }

    [HttpPost("Users")]
    public async Task<IActionResult> Add(string app, RequestUserAdd request, CancellationToken cancellationToken)
    {
        await serviceMembership.Add(app, UserID, request, cancellationToken);

        return NoContent();
    }

    [HttpPut("Users/{id:guid}/Role")]
    public async Task<IActionResult> SetRole(string app, Guid id, RequestRoleAssign request, CancellationToken cancellationToken)
    {
        await serviceMembership.SetRole(app, UserID, id, request.RoleID, cancellationToken);

        return NoContent();
    }

    [HttpDelete("Users/{id:guid}/Data")]
    public async Task<IActionResult> DeleteData(string app, Guid id, CancellationToken cancellationToken)
    {
        await serviceMembership.DeleteData(app, UserID, id, cancellationToken);

        return NoContent();
    }

    [HttpGet("Requests")]
    public async Task<ActionResult<List<ResponseAccessRequest>>> Requests(string app, CancellationToken cancellationToken)
    {
        return await serviceMembership.Requests(app, UserID, cancellationToken);
    }

    [HttpPost("Requests/{userID:guid}/Approve")]
    public async Task<IActionResult> Approve(string app, Guid userID, RequestRoleAssign request, CancellationToken cancellationToken)
    {
        await serviceMembership.Approve(app, UserID, userID, request.RoleID, cancellationToken);

        return NoContent();
    }

    [HttpDelete("Requests/{userID:guid}")]
    public async Task<IActionResult> Dismiss(string app, Guid userID, CancellationToken cancellationToken)
    {
        await serviceMembership.Dismiss(app, UserID, userID, cancellationToken);

        return NoContent();
    }
}
