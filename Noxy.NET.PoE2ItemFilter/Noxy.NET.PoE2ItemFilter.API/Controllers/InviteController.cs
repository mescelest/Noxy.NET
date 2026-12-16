using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.PoE2ItemFilter.API.Authorization;
using Noxy.NET.Shared.Server.Commands;
using Noxy.NET.Shared.Server.Queries;
using Noxy.NET.Shared.Server.Requests;

namespace Noxy.NET.PoE2ItemFilter.API.Controllers;

[Authorize(Policy = PolicyNames.Administrator)]
[Route("invites")]
[ApiController]
public class InviteController(IMediator mediator) : UserControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ResponseInviteCreated>> Create(RequestInviteCreate request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(UserID), cancellationToken);
    }

    [HttpGet]
    public async Task<ActionResult<List<ResponseInvite>>> GetList(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryInviteList(UserID), cancellationToken);
    }

    [HttpGet("options")]
    public async Task<ActionResult<ResponseInviteOptions>> GetOptions(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryInviteOptions(), cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Revoke(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandInviteRevoke(id), cancellationToken);

        return NoContent();
    }
}
