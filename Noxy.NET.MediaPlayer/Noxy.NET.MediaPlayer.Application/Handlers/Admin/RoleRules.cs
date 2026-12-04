using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

/// <summary>The rules for roles and rights that more than one handler shares.</summary>
public static class RoleRules
{
    public const int MaxNameLength = 50;

    public static string CleanName(string name)
    {
        string clean = name.Trim();
        if (clean.Length is 0 or > MaxNameLength) throw new InvalidRoleOperationException($"The name must be 1 to {MaxNameLength} characters.");

        return clean;
    }

    // A role can only contain rights its editor holds: nobody hands out more than they have.
    public static async Task<RightEnum> CheckRights(IRightsService serviceRights, Guid userID, int rights, CancellationToken cancellationToken)
    {
        if (!RightSet.IsValid(rights)) throw new InvalidRoleOperationException("The rights are not valid.");

        UserRights editor = await serviceRights.Get(userID, cancellationToken);
        if (!editor.Covers((RightEnum)rights)) throw new InvalidRoleOperationException("A role can only contain rights you hold yourself.");

        return (RightEnum)rights;
    }
}
