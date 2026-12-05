using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;

namespace Noxy.NET.MediaPlayer.API.Authorization;

/// <summary>Checks the rights from the database on every request; nothing is read from the token but who the user is.</summary>
public class RightAuthorizationHandler(IRightsService serviceRights) : IAuthorizationHandler
{
    public async Task HandleAsync(AuthorizationHandlerContext context)
    {
        if (!Guid.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid userID)) return;

        UserRights? rights = null;
        foreach (IAuthorizationRequirement requirement in context.PendingRequirements.ToList())
        {
            if (requirement is not (RightRequirement or AdministratorRequirement)) continue;

            rights ??= await serviceRights.Get(userID);
            bool isMet = requirement switch
            {
                RightRequirement right => rights.HasAny(right.AnyOf),
                _ => rights.IsAdministrator
            };

            if (isMet) context.Succeed(requirement);
        }
    }
}
