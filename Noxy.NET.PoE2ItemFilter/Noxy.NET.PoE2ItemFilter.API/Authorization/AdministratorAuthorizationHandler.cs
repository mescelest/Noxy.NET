using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.Shared.Server.Configurations;
using Noxy.NET.Shared.Server.Entities;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.API.Authorization;

/// <summary>Checked from the database and the config on every request, never from the token.</summary>
public class AdministratorAuthorizationHandler(IAccountUnitOfWorkFactory factoryUnitOfWork, IOptionsMonitor<ConfigRegistration> configRegistration) : AuthorizationHandler<AdministratorRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdministratorRequirement requirement)
    {
        if (!Guid.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid userID)) return;

        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();
        EntityUser? user = await uow.Authentication.FindUserByID(userID);

        // Only for a verified email: nobody gets there by registering an address first.
        if (user is { State: UserStateEnum.Active, IsEmailVerified: true } && configRegistration.CurrentValue.IsAdministratorEmail(user.Email)) context.Succeed(requirement);
    }
}
