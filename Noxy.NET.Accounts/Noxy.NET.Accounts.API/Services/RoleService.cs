namespace Noxy.NET.Accounts.API.Services;

/// <summary>An app's roles and its sign-up settings.</summary>
public class RoleService(IDbContextFactory<AccountsContext> factory, AccessService serviceAccess)
{
    public async Task<List<ResponseAppRole>> List(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        await serviceAccess.Require(callerID, appKey, AppRightEnum.ManageUsers | AppRightEnum.ManageRoles, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        List<TableRole> roles = await context.Role.AsNoTracking().Where(x => x.AppKey == appKey).OrderBy(x => x.Name).ToListAsync(cancellationToken);

        Dictionary<Guid, int> counts = await context.Membership
            .Where(x => x.AppKey == appKey && x.RoleID != null)
            .GroupBy(x => x.RoleID!.Value)
            .ToDictionaryAsync(x => x.Key, x => x.Count(), cancellationToken);
        Guid defaultID = (await context.App.SingleAsync(x => x.Key == appKey, cancellationToken)).DefaultRoleID;

        return [.. roles.Select(x => Response(x, counts.GetValueOrDefault(x.ID), x.ID == defaultID))];
    }

    public async Task<ResponseAppRole> Create(string appKey, Guid callerID, RequestAppRoleSave request, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireEditor(appKey, callerID, cancellationToken);
        AppRightEnum rights = RightsOf(request, caller);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableRole role = new() { AppKey = appKey, Name = await NameOf(context, appKey, request, null, cancellationToken), Rights = rights };
        context.Role.Add(role);
        await context.SaveChangesAsync(cancellationToken);

        return Response(role, 0, false);
    }

    public async Task<ResponseAppRole> Update(string appKey, Guid callerID, Guid roleID, RequestAppRoleSave request, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireEditor(appKey, callerID, cancellationToken);
        AppRightEnum rights = RightsOf(request, caller);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableRole role = await FindEditable(context, appKey, roleID, caller, cancellationToken);
        role.Name = await NameOf(context, appKey, request, roleID, cancellationToken);
        role.Rights = rights;
        await context.SaveChangesAsync(cancellationToken);

        int count = await context.Membership.CountAsync(x => x.RoleID == roleID, cancellationToken);
        bool isDefault = await context.App.AnyAsync(x => x.DefaultRoleID == roleID, cancellationToken);

        return Response(role, count, isDefault);
    }

    public async Task Delete(string appKey, Guid callerID, Guid roleID, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireEditor(appKey, callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableRole role = await FindEditable(context, appKey, roleID, caller, cancellationToken);
        if (await context.App.AnyAsync(x => x.Key == appKey && x.DefaultRoleID == roleID, cancellationToken)) throw RefusedException.Conflict("It is the default role. Choose another default first.");
        if (await context.Membership.AnyAsync(x => x.RoleID == roleID, cancellationToken)) throw RefusedException.Conflict("Someone has this role. Give them another first.");

        context.Role.Remove(role);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ResponseAppSettings> Settings(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        await RequireAdministrator(appKey, callerID, cancellationToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableApp app = await context.App.SingleAsync(x => x.Key == appKey, cancellationToken);

        return new() { Mode = app.RegistrationMode, DefaultRoleID = app.DefaultRoleID };
    }

    public async Task SaveSettings(string appKey, Guid callerID, RequestAppSettings request, CancellationToken cancellationToken)
    {
        await RequireAdministrator(appKey, callerID, cancellationToken);
        if (appKey == ConfigApps.AccountsKey) throw RefusedException.Forbidden("The login server has no settings of this kind.");
        if (!Enum.IsDefined(request.Mode)) throw RefusedException.BadRequest("There is no such sign-up mode.");

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableRole? role = await context.Role.FirstOrDefaultAsync(x => x.ID == request.DefaultRoleID && x.AppKey == appKey, cancellationToken);
        if (role is null || role.Kind == RoleKindEnum.Administrator) throw RefusedException.BadRequest("The default role must be one of this app's, and not Administrator.");

        TableApp app = await context.App.SingleAsync(x => x.Key == appKey, cancellationToken);
        app.RegistrationMode = request.Mode;
        app.DefaultRoleID = role.ID;
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task RequireAdministrator(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        if (!(await serviceAccess.Resolve(callerID, appKey, cancellationToken)).IsAdministrator) throw RefusedException.Forbidden();
    }

    private Task<ResponseAccess> RequireEditor(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        if (appKey == ConfigApps.AccountsKey) throw RefusedException.Forbidden("The login server has no roles to edit.");

        return serviceAccess.Require(callerID, appKey, AppRightEnum.ManageRoles, cancellationToken);
    }

    private static AppRightEnum RightsOf(RequestAppRoleSave request, ResponseAccess caller)
    {
        if ((request.Rights & ~(int)AppRightEnum.All) != 0) throw RefusedException.BadRequest("There is no such right.");
        if ((request.Rights & ~caller.Rights) != 0) throw RefusedException.Forbidden("A role cannot hold rights you do not have.");

        return (AppRightEnum)request.Rights;
    }

    private static async Task<string> NameOf(AccountsContext context, string appKey, RequestAppRoleSave request, Guid? roleID, CancellationToken cancellationToken)
    {
        string name = request.Name.Trim();
        if (name.Length == 0) throw RefusedException.BadRequest("A name is needed.");
        // The column ignores case, so this does too.
        if (await context.Role.AnyAsync(x => x.AppKey == appKey && x.Name == name && x.ID != roleID, cancellationToken)) throw RefusedException.Conflict("There is a role with that name.");

        return name;
    }

    private static async Task<TableRole> FindEditable(AccountsContext context, string appKey, Guid roleID, ResponseAccess caller, CancellationToken cancellationToken)
    {
        TableRole role = await context.Role.FirstOrDefaultAsync(x => x.ID == roleID && x.AppKey == appKey, cancellationToken) ?? throw RefusedException.NotFound("The role was not found.");
        if (role.Kind != RoleKindEnum.Custom) throw RefusedException.Forbidden("The built-in roles cannot be changed.");
        if (((int)role.Rights & ~caller.Rights) != 0) throw RefusedException.Forbidden("The role has rights you do not have.");

        return role;
    }

    private static ResponseAppRole Response(TableRole role, int userCount, bool isDefault)
    {
        return new() { ID = role.ID, Name = role.Name, Rights = (int)role.Rights, IsBuiltIn = role.Kind != RoleKindEnum.Custom, UserCount = userCount, IsDefault = isDefault };
    }
}
