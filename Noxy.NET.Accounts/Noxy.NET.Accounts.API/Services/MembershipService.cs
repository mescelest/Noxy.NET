namespace Noxy.NET.Accounts.API.Services;

/// <summary>Who has which role in an app: joining on sign-in, and what those who manage users do.</summary>
public class MembershipService(
    IDbContextFactory<AccountsContext> factory,
    AppCatalog catalog,
    AccessService serviceAccess,
    AppDataService serviceAppData,
    IMailSender senderMail,
    IOptionsMonitor<ConfigRegistration> configRegistration)
{
    // A server nobody can ever administer stays closed, whatever was saved.
    public RegistrationModeEnum ModeOf(TableApp app)
    {
        return configRegistration.CurrentValue.HasAdministrator ? app.RegistrationMode : RegistrationModeEnum.Closed;
    }

    /// <summary>
    ///     On a sign-in: someone who has never been in an open app gets its default role. One whose role was taken away has a membership, so does not.
    ///     The owner gets one too, so that the app's list shows who uses it. The caller saves.
    /// </summary>
    public async Task Join(AccountsContext context, TableUser user, string appKey, CancellationToken cancellationToken)
    {
        if (await context.Membership.AnyAsync(x => x.UserID == user.ID && x.AppKey == appKey, cancellationToken)) return;

        TableApp app = await context.App.SingleAsync(x => x.Key == appKey, cancellationToken);
        if (!serviceAccess.IsOwner(user) && ModeOf(app) != RegistrationModeEnum.Open) return;

        await Give(context, user.ID, appKey, app.DefaultRoleID, cancellationToken);
    }

    /// <summary>Gives the role, which also answers a waiting request. The caller saves.</summary>
    public async Task Give(AccountsContext context, Guid userID, string appKey, Guid roleID, CancellationToken cancellationToken)
    {
        TableMembership? membership = await context.Membership.FirstOrDefaultAsync(x => x.UserID == userID && x.AppKey == appKey, cancellationToken);
        if (membership is null)
        {
            membership = new() { UserID = userID, AppKey = appKey };
            context.Membership.Add(membership);
        }

        membership.RoleID = roleID;
        membership.IsDataDeleted = false;

        context.Request.RemoveRange(await context.Request.Where(x => x.UserID == userID && x.AppKey == appKey).ToListAsync(cancellationToken));
    }

    public async Task<List<ResponseAppUser>> List(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        await RequireManager(appKey, callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        List<TableMembership> memberships = await context.Membership.AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Role)
            .Where(x => x.AppKey == appKey && (x.RoleID != null || !x.IsDataDeleted))
            .OrderBy(x => x.User!.Email)
            .ToListAsync(cancellationToken);

        return
        [
            .. memberships.Select(x =>
            {
                bool isOwner = serviceAccess.IsOwner(x.User!);

                return new ResponseAppUser
                {
                    ID = x.UserID,
                    Email = x.User!.Email,
                    RoleID = x.RoleID,
                    RoleName = isOwner ? DatabaseInitializer.AdministratorRoleName : x.Role?.Name,
                    IsOwner = isOwner,
                    IsBanned = x.User.IsBanned
                };
            })
        ];
    }

    public async Task Add(string appKey, Guid callerID, RequestUserAdd request, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireManager(appKey, callerID, cancellationToken);
        string email = SignUpService.Normalize(request.Email);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableUser user = await context.User.FirstOrDefaultAsync(x => x.Email == email, cancellationToken) ?? throw RefusedException.NotFound("Nobody has an account with that email.");

        await Assign(context, appKey, callerID, caller, user, request.RoleID, true, cancellationToken);
    }

    /// <summary>Changes, or with no role takes away, the role of someone in the app.</summary>
    public async Task SetRole(string appKey, Guid callerID, Guid userID, Guid? roleID, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireManager(appKey, callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableMembership membership = await FindMembership(context, appKey, userID, cancellationToken);

        if (roleID is { } given)
        {
            bool isRequested = await context.Request.AnyAsync(x => x.UserID == userID && x.AppKey == appKey, cancellationToken);
            await Assign(context, appKey, callerID, caller, membership.User!, given, isRequested, cancellationToken);
            return;
        }

        EnsureMayChange(appKey, callerID, caller, membership.User!, membership.Role);
        membership.RoleID = null;

        // An invite still waiting for them would let them straight back in.
        string email = membership.User!.Email;
        DateTime now = DateTime.UtcNow;
        foreach (TableInvite invite in await context.Invite.Where(x => x.AppKey == appKey && x.EmailBound == email && x.UsedByUserID == null && x.TimeRevoked == null).ToListAsync(cancellationToken))
        {
            invite.TimeRevoked = now;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteData(string appKey, Guid callerID, Guid userID, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireManager(appKey, callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableMembership membership = await FindMembership(context, appKey, userID, cancellationToken);
        EnsureMayChange(appKey, callerID, caller, membership.User!, membership.Role);
        if (membership.RoleID is not null) throw RefusedException.Conflict("Take their role away before deleting their data.");

        if (!await serviceAppData.Delete(appKey, userID, cancellationToken)) throw RefusedException.BadGateway("The service could not delete their data. Nothing is marked as deleted.");

        membership.IsDataDeleted = true;
        await context.SaveChangesAsync(CancellationToken.None);
    }

    public async Task<List<ResponseAccessRequest>> Requests(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        await RequireManager(appKey, callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);

        return await context.Request
            .Where(x => x.AppKey == appKey)
            .OrderBy(x => x.TimeCreated)
            .Select(x => new ResponseAccessRequest { UserID = x.UserID, Email = x.User!.Email, TimeCreated = x.TimeCreated })
            .ToListAsync(cancellationToken);
    }

    public async Task Approve(string appKey, Guid callerID, Guid userID, Guid? roleID, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireManager(appKey, callerID, cancellationToken);
        Guid given = roleID ?? throw RefusedException.BadRequest("A role is needed.");

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableRequest request = await context.Request.Include(x => x.User).FirstOrDefaultAsync(x => x.AppKey == appKey && x.UserID == userID, cancellationToken)
                               ?? throw RefusedException.NotFound("There is no request from them.");

        await Assign(context, appKey, callerID, caller, request.User!, given, true, cancellationToken);
    }

    public async Task Dismiss(string appKey, Guid callerID, Guid userID, CancellationToken cancellationToken)
    {
        await RequireManager(appKey, callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        await context.Request.Where(x => x.AppKey == appKey && x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
    }

    private Task<ResponseAccess> RequireManager(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        return serviceAccess.Require(callerID, appKey, AppRightEnum.ManageUsers, cancellationToken);
    }

    // Gives the role after the checks, saves, and mails someone who was let in by it.
    private async Task Assign(AccountsContext context, string appKey, Guid callerID, ResponseAccess caller, TableUser user, Guid roleID, bool isMailed, CancellationToken cancellationToken)
    {
        TableRole role = await context.Role.FirstOrDefaultAsync(x => x.ID == roleID && x.AppKey == appKey, cancellationToken) ?? throw RefusedException.NotFound("The role was not found.");
        TableRole? current = await context.Membership.Where(x => x.UserID == user.ID && x.AppKey == appKey).Select(x => x.Role).FirstOrDefaultAsync(cancellationToken);
        EnsureMayChange(appKey, callerID, caller, user, current, role);

        await Give(context, user.ID, appKey, role.ID, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        if (!isMailed || current is not null) return;

        ConfigApp app = catalog.Find(appKey)!;
        AccessMail mail = AccessMail.Compose(app.Name, app.Address);
        await senderMail.Send(user.Email, mail.Subject, mail.Body);
    }

    // Nobody changes themselves or the owner, or anyone who has, or would get, rights they lack themselves. Administrator is the owner's to give and take.
    private void EnsureMayChange(string appKey, Guid callerID, ResponseAccess caller, TableUser target, params TableRole?[] roles)
    {
        if (appKey == ConfigApps.AccountsKey) throw RefusedException.Forbidden("The login server has no roles to give.");
        if (target.ID == callerID) throw RefusedException.Forbidden("You cannot change your own access.");
        if (serviceAccess.IsOwner(target)) throw RefusedException.Forbidden("The owner cannot be changed.");

        foreach (TableRole? role in roles)
        {
            if (role is null) continue;
            if (role.Kind == RoleKindEnum.Administrator && !caller.IsOwner) throw RefusedException.Forbidden("Only the owner gives or takes away Administrator.");
            if (((int)role.Rights & ~caller.Rights) != 0) throw RefusedException.Forbidden("Their role has rights you do not have.");
        }
    }

    private static async Task<TableMembership> FindMembership(AccountsContext context, string appKey, Guid userID, CancellationToken cancellationToken)
    {
        return await context.Membership.Include(x => x.User).Include(x => x.Role).FirstOrDefaultAsync(x => x.AppKey == appKey && x.UserID == userID, cancellationToken)
               ?? throw RefusedException.NotFound("They are not in this app.");
    }
}
