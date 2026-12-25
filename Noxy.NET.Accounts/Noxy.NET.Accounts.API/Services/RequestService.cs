namespace Noxy.NET.Accounts.API.Services;

/// <summary>Asking to be let into an app.</summary>
public class RequestService(IDbContextFactory<AccountsContext> factory, AccessService serviceAccess)
{
    public async Task Create(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        if (appKey == ConfigApps.AccountsKey) throw RefusedException.Forbidden("The login server is the owner's alone.");

        ResponseAccess access = await serviceAccess.Resolve(callerID, appKey, cancellationToken);
        if (access.HasAccess) throw RefusedException.Conflict("You already have access.");
        if (access.IsRequested) return;

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        context.Request.Add(new() { UserID = callerID, AppKey = appKey });
        await context.SaveChangesAsync(cancellationToken);
    }
}
