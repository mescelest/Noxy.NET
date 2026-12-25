namespace Noxy.NET.Accounts.API.Services;

/// <summary>What the owner does to whole accounts.</summary>
public class AccountService(IDbContextFactory<AccountsContext> factory, AppCatalog catalog, AccessService serviceAccess, AppDataService serviceAppData, TimeProvider time)
{
    public async Task<List<ResponseAccount>> List(Guid callerID, CancellationToken cancellationToken)
    {
        await RequireOwner(callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        List<TableUser> users = await context.User.AsNoTracking().OrderBy(x => x.Email).ToListAsync(cancellationToken);
        ILookup<Guid, TableMembership> memberships = (await context.Membership.AsNoTracking()
                .Include(x => x.Role)
                .Where(x => x.AppKey != ConfigApps.AccountsKey)
                .OrderBy(x => x.AppKey)
                .ToListAsync(cancellationToken))
            .ToLookup(x => x.UserID);

        return
        [
            .. users.Select(x => new ResponseAccount
            {
                ID = x.ID,
                Email = x.Email,
                IsBanned = x.IsBanned,
                IsOwner = serviceAccess.IsOwner(x),
                AppList = [.. memberships[x.ID].Select(m => new ResponseAccountApp { AppKey = m.AppKey, RoleName = m.Role?.Name })]
            })
        ];
    }

    public async Task Ban(Guid callerID, Guid userID, CancellationToken cancellationToken)
    {
        await RequireOwner(callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        await Ban(context, await FindOther(context, userID, cancellationToken), cancellationToken);
    }

    public async Task Unban(Guid callerID, Guid userID, CancellationToken cancellationToken)
    {
        await RequireOwner(callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableUser user = await FindOther(context, userID, cancellationToken);
        user.IsBanned = false;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid callerID, Guid userID, CancellationToken cancellationToken)
    {
        await RequireOwner(callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableUser user = await FindOther(context, userID, cancellationToken);

        // Banned first, so that they cannot make new data while the old is deleted, or if it fails halfway.
        await Ban(context, user, cancellationToken);

        List<TableMembership> memberships = await context.Membership
            .Where(x => x.UserID == userID && !x.IsDataDeleted && x.AppKey != ConfigApps.AccountsKey)
            .ToListAsync(cancellationToken);
        List<string> failed = [];
        foreach (TableMembership membership in memberships)
        {
            if (!await serviceAppData.Delete(membership.AppKey, userID, cancellationToken))
            {
                failed.Add(catalog.Find(membership.AppKey)?.Name ?? membership.AppKey);
                continue;
            }

            // Saved one by one, so that a repeat only asks the services that are left.
            membership.IsDataDeleted = true;
            membership.RoleID = null;
            await context.SaveChangesAsync(CancellationToken.None);
        }

        if (failed.Count > 0) throw RefusedException.BadGateway($"Their data could not be deleted in {string.Join(", ", failed)}. The account is banned and not deleted; try again.");

        context.User.Remove(user);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task Ban(AccountsContext context, TableUser user, CancellationToken cancellationToken)
    {
        DateTime now = time.GetUtcNow().UtcDateTime;
        user.IsBanned = true;
        await context.SaveChangesAsync(cancellationToken);

        await context.RefreshToken.Where(x => x.UserID == user.ID && x.TimeRevoked == null).ExecuteUpdateAsync(s => s.SetProperty(x => x.TimeRevoked, now), cancellationToken);
        await context.Invite.Where(x => x.CreatedByUserID == user.ID && x.UsedByUserID == null && x.TimeRevoked == null).ExecuteUpdateAsync(s => s.SetProperty(x => x.TimeRevoked, now), cancellationToken);
    }

    private async Task<TableUser> FindOther(AccountsContext context, Guid userID, CancellationToken cancellationToken)
    {
        TableUser user = await context.User.FirstOrDefaultAsync(x => x.ID == userID, cancellationToken) ?? throw RefusedException.NotFound("The account was not found.");

        return serviceAccess.IsOwner(user) ? throw RefusedException.Forbidden("The owner cannot be banned or deleted.") : user;
    }

    private async Task RequireOwner(Guid callerID, CancellationToken cancellationToken)
    {
        if (!(await serviceAccess.Resolve(callerID, ConfigApps.AccountsKey, cancellationToken)).IsOwner) throw RefusedException.Forbidden();
    }
}
