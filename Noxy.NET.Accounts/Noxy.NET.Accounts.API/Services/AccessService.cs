namespace Noxy.NET.Accounts.API.Services;

/// <summary>The one place that works out what a person may do in an app.</summary>
public class AccessService(IDbContextFactory<AccountsContext> factory, IOptionsMonitor<ConfigRegistration> configRegistration)
{
    public bool IsOwner(TableUser user)
    {
        return user.IsEmailVerified && configRegistration.CurrentValue.IsAdministratorEmail(user.Email);
    }

    /// <summary>The caller's access, if their role in the app holds the right; a 403 otherwise.</summary>
    public async Task<ResponseAccess> Require(Guid userID, string appKey, AppRightEnum right, CancellationToken cancellationToken = default)
    {
        ResponseAccess access = await Resolve(userID, appKey, cancellationToken);

        return (access.Rights & (int)right) != 0 ? access : throw RefusedException.Forbidden();
    }

    public async Task<ResponseAccess> Resolve(Guid userID, string appKey, CancellationToken cancellationToken = default)
    {
        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);

        TableUser user = await context.User.AsNoTracking().FirstOrDefaultAsync(x => x.ID == userID, cancellationToken) ?? throw new AuthenticationFailedException();
        TableRole? role = await context.Membership.Where(x => x.UserID == userID && x.AppKey == appKey).Select(x => x.Role).FirstOrDefaultAsync(cancellationToken);
        bool isRequested = await context.Request.AnyAsync(x => x.UserID == userID && x.AppKey == appKey, cancellationToken);

        if (IsOwner(user))
        {
            return new() { Email = user.Email, RoleName = DatabaseInitializer.AdministratorRoleName, Rights = (int)AppRightEnum.All, HasAccess = true, IsAdministrator = true, IsOwner = true };
        }

        // Only the owner has anything to do on the login server itself.
        if (appKey == ConfigApps.AccountsKey) role = null;

        return new()
        {
            Email = user.Email,
            RoleName = role?.Name,
            Rights = (int)(role?.Rights ?? AppRightEnum.None),
            HasAccess = role is not null,
            IsAdministrator = role?.Kind == RoleKindEnum.Administrator,
            IsRequested = isRequested
        };
    }
}
