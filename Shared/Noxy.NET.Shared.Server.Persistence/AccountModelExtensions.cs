using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Shared.Server.Persistence;

public static class AccountModelExtensions
{
    /// <summary>The account tables: users, external logins, refresh tokens and invites.</summary>
    public static ModelBuilder ApplyAccountConfigurations(this ModelBuilder builder)
    {
        return builder.ApplyConfigurationsFromAssembly(typeof(AccountModelExtensions).Assembly);
    }
}
