using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.API.Authorization;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Application.Requests.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.Shared.Server.Commands;
using Noxy.NET.Shared.Server.Queries;
using Noxy.NET.Shared.Server.Requests;

namespace Noxy.NET.MediaPlayer.API.Controllers;

[Route("[controller]")]
[ApiController]
public class AdminController(IMediator mediator) : UserControllerBase
{
    // What the signed-in user may do; any signed-in user can ask, since the app uses it to decide which buttons to show.
    [HttpGet("Rights/Mine")]
    public async Task<ActionResult<ResponseMyRights>> GetMyRights(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryRightsMine(UserID), cancellationToken);
    }

    #region -- Invites --

    [Authorize(Policy = PolicyNames.ManageInvites)]
    [HttpPost("Invites")]
    public async Task<ActionResult<ResponseInviteCreated>> CreateInvite(RequestInviteCreate request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(UserID), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageInvites)]
    [HttpGet("Invites")]
    public async Task<ActionResult<List<ResponseInvite>>> GetInviteList(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryInviteList(UserID), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageInvites)]
    [HttpGet("Invites/Options")]
    public async Task<ActionResult<ResponseInviteOptions>> GetInviteOptions(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryInviteOptions(), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageInvites)]
    [HttpPost("Invites/{id:guid}/Revoke")]
    public async Task<ActionResult> RevokeInvite(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandInviteRevoke(id), cancellationToken);

        return NoContent();
    }

    #endregion -- Invites --

    #region -- Roles --

    [Authorize(Policy = PolicyNames.ManageUsersOrManageRoles)]
    [HttpGet("Roles")]
    public async Task<ActionResult<List<ResponseRole>>> GetRoleList(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryRoleList(), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageRoles)]
    [HttpPost("Roles")]
    public async Task<ActionResult<ResponseRole>> CreateRole(RequestRoleSave request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCreateCommand(UserID), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageRoles)]
    [HttpPut("Roles/{id:guid}")]
    public async Task<ActionResult<ResponseRole>> UpdateRole(Guid id, RequestRoleSave request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToUpdateCommand(UserID, id), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageRoles)]
    [HttpDelete("Roles/{id:guid}")]
    public async Task<ActionResult> DeleteRole(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandRoleDelete(UserID, id), cancellationToken);

        return NoContent();
    }

    #endregion -- Roles --

    #region -- Users --

    [Authorize(Policy = PolicyNames.ManageUsersOrRemoveUsers)]
    [HttpGet("Users")]
    public async Task<ActionResult<List<ResponseUser>>> GetUserList(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryUserList(), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageUsers)]
    [HttpPut("Users/{id:guid}/Role")]
    public async Task<ActionResult> SetUserRole(Guid id, RequestRoleSet request, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandUserRoleSet(UserID, id, request.RoleID), cancellationToken);

        return NoContent();
    }

    [Authorize(Policy = PolicyNames.RemoveUsers)]
    [HttpPost("Users/{id:guid}/SoftRemove")]
    public async Task<ActionResult> SoftRemoveUser(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandUserSoftRemove(UserID, id), cancellationToken);

        return NoContent();
    }

    [Authorize(Policy = PolicyNames.RemoveUsers)]
    [HttpPost("Users/{id:guid}/Restore")]
    public async Task<ActionResult> RestoreUser(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandUserRestore(id), cancellationToken);

        return NoContent();
    }

    [Authorize(Policy = PolicyNames.RemoveUsers)]
    [HttpPost("Users/{id:guid}/HardRemove")]
    public async Task<ActionResult> HardRemoveUser(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandUserHardRemove(UserID, id), cancellationToken);

        return NoContent();
    }

    #endregion -- Users --

    #region -- Registration --

    [Authorize(Policy = PolicyNames.ManageUsers)]
    [HttpGet("Registration/DefaultRole")]
    public async Task<ActionResult<ResponseDefaultRole>> GetDefaultRole(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryDefaultRole(), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.ManageUsers)]
    [HttpPut("Registration/DefaultRole")]
    public async Task<ActionResult> SetDefaultRole(RequestRoleSet request, CancellationToken cancellationToken)
    {
        await mediator.Send(new CommandDefaultRoleSet(UserID, request.RoleID), cancellationToken);

        return NoContent();
    }

    // Not a right a role can hold: only an administrator, derived from the config, changes who may sign up.
    [Authorize(Policy = PolicyNames.Administrator)]
    [HttpPut("Registration/Mode")]
    public async Task<ActionResult> SetRegistrationMode(RequestRegistrationModeSet request, CancellationToken cancellationToken)
    {
        await mediator.Send(request.ToCommand(), cancellationToken);

        return NoContent();
    }

    #endregion -- Registration --

    #region -- Genre suggestions --

    // Any signed-in user can ask, since the app uses it to decide whether to offer suggestions.
    [HttpGet("GenreSuggestions")]
    public async Task<ActionResult<ResponseGenreSuggestionStatus>> GetGenreSuggestionStatus(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryGenreSuggestionStatus(), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.Administrator)]
    [HttpPut("GenreSuggestions")]
    public async Task<ActionResult> SetGenreSuggestions(RequestGenreSuggestionSet request, CancellationToken cancellationToken)
    {
        await mediator.Send(request.ToCommand(), cancellationToken);

        return NoContent();
    }

    #endregion -- Genre suggestions --
}
