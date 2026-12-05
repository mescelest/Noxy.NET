using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

/// <summary>What the removal handlers share.</summary>
public static class UserRemoval
{
    // You cannot remove yourself, or an administrator: the owner can never be locked out, and nobody removes themselves by accident.
    public static async Task<EntityUser> FindRemovable(IUnitOfWork uow, IRightsService serviceRights, Guid userID, Guid targetUserID, CancellationToken cancellationToken)
    {
        EntityUser target = await uow.Authentication.FindUserByID(targetUserID, cancellationToken) ?? throw new UserNotFoundException();

        if (target.ID == userID) throw new ForbiddenException("You cannot remove yourself.");
        if ((await serviceRights.Get(target.ID, cancellationToken)).IsAdministrator) throw new ForbiddenException("An administrator cannot be removed.");

        return target;
    }

    // The account is shut at once, whatever else happens: no sign-in, no refresh, and its unused invites are of no use to anyone.
    public static async Task Shut(IUnitOfWork uow, Guid userID, DateTime now, CancellationToken cancellationToken)
    {
        await uow.Authentication.RevokeAllRefreshTokens(userID, now, cancellationToken);
        await uow.Admin.RevokeUnusedInvitesOf(userID, now, cancellationToken);
    }
}
