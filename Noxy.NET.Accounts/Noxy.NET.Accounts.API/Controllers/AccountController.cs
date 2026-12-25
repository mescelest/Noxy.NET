using Microsoft.AspNetCore.Mvc;

namespace Noxy.NET.Accounts.API.Controllers;

// Only under the login server's own app: the route says so, and the token has to be one for it.
[Route("apps/{app:regex(^accounts$)}/Accounts")]
[ApiController]
public class AccountController(AccountService serviceAccount) : UserControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ResponseAccount>>> List(CancellationToken cancellationToken)
    {
        return await serviceAccount.List(UserID, cancellationToken);
    }

    [HttpPost("{id:guid}/Ban")]
    public async Task<IActionResult> Ban(Guid id, CancellationToken cancellationToken)
    {
        await serviceAccount.Ban(UserID, id, cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:guid}/Unban")]
    public async Task<IActionResult> Unban(Guid id, CancellationToken cancellationToken)
    {
        await serviceAccount.Unban(UserID, id, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await serviceAccount.Delete(UserID, id, cancellationToken);

        return NoContent();
    }
}
