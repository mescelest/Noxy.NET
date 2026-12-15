using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Noxy.NET.PoE2ItemFilter.API.Authorization;
using Noxy.NET.PoE2ItemFilter.API.Models;
using Noxy.NET.PoE2ItemFilter.ServerPersistence;

namespace Noxy.NET.PoE2ItemFilter.API.Controllers;

// Reading the mode is GET /Auth/RegistrationMode, which needs no sign-in.
[Authorize(Policy = PolicyNames.Administrator)]
[Route("registration-mode")]
[ApiController]
public class RegistrationController(ServerRegistrationPolicy policy) : ControllerBase
{
    [HttpPut]
    public async Task<ActionResult> Put(RequestRegistrationMode request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Mode)) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "The registration mode is not valid.");

        await policy.SetMode(request.Mode, cancellationToken);

        return NoContent();
    }
}
