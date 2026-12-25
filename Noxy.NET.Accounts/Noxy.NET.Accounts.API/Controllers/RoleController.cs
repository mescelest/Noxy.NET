using Microsoft.AspNetCore.Mvc;

namespace Noxy.NET.Accounts.API.Controllers;

[Route("apps/{app}/Roles")]
[ApiController]
public class RoleController(RoleService serviceRole) : UserControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ResponseAppRole>>> List(string app, CancellationToken cancellationToken)
    {
        return await serviceRole.List(app, UserID, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<ResponseAppRole>> Create(string app, RequestAppRoleSave request, CancellationToken cancellationToken)
    {
        return await serviceRole.Create(app, UserID, request, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ResponseAppRole>> Update(string app, Guid id, RequestAppRoleSave request, CancellationToken cancellationToken)
    {
        return await serviceRole.Update(app, UserID, id, request, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(string app, Guid id, CancellationToken cancellationToken)
    {
        await serviceRole.Delete(app, UserID, id, cancellationToken);

        return NoContent();
    }
}
