using Microsoft.AspNetCore.Mvc;

namespace Noxy.NET.Accounts.API.Controllers;

[Route("apps/{app}/Settings")]
[ApiController]
public class SettingsController(RoleService serviceRole) : UserControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResponseAppSettings>> Get(string app, CancellationToken cancellationToken)
    {
        return await serviceRole.Settings(app, UserID, cancellationToken);
    }

    [HttpPut]
    public async Task<IActionResult> Save(string app, RequestAppSettings request, CancellationToken cancellationToken)
    {
        await serviceRole.SaveSettings(app, UserID, request, cancellationToken);

        return NoContent();
    }
}
