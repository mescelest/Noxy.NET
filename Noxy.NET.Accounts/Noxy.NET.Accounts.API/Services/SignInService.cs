using Microsoft.EntityFrameworkCore.Storage;

namespace Noxy.NET.Accounts.API.Services;

public class SignInService(
    IDbContextFactory<AccountsContext> factory,
    SignUpService serviceSignUp,
    MembershipService serviceMembership,
    TokenIssuer issuer,
    IPasswordHashService servicePasswordHash,
    ITokenService serviceToken,
    IGoogleTokenService serviceGoogleToken,
    TimeProvider time)
{
    public async Task<ResponseAuthentication> SignUp(string appKey, RequestSignUp request, CancellationToken cancellationToken)
    {
        // Hashing is slow on purpose, so it is done before the transaction, which holds the database's write lock.
        string passwordHash = servicePasswordHash.Hash(request.Password);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        string email = SignUpService.Normalize(request.Email);
        TableUser? existing = await context.User.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
        if (existing is not null) throw existing.IsBanned ? new AccountBannedException() : new EmailAlreadyInUseException();

        TableUser user = await serviceSignUp.Create(context, appKey, email, passwordHash, request.InviteCode, request.SetupKey, false, cancellationToken);

        return await Finish(context, transaction, user, appKey, cancellationToken);
    }

    public async Task<ResponseAuthentication> SignIn(string appKey, RequestSignIn request, CancellationToken cancellationToken)
    {
        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);

        string email = SignUpService.Normalize(request.Email);
        TableUser? user = await context.User.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

        // Verify even when there is no user, so an unknown email takes as long as a wrong password.
        bool isPasswordValid = servicePasswordHash.Verify(request.Password, user?.PasswordHash);
        // A banned account looks like a wrong password.
        if (user is null || !isPasswordValid || user.IsBanned) throw new AuthenticationFailedException();

        // Only now: the transaction holds the database's write lock, and verifying a password is slow on purpose.
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await serviceMembership.Join(context, user, appKey, cancellationToken);

        return await Finish(context, transaction, user, appKey, cancellationToken);
    }

    public async Task<ResponseAuthentication> SignInWithGoogle(string appKey, RequestSignInGoogle request, CancellationToken cancellationToken)
    {
        GoogleIdentity identity = await serviceGoogleToken.Validate(request.IdToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Google's user ID is the identity, not the email: emails can change, and can be reused by someone else.
        TableUser? user = await context.ExternalLogin
            .Where(x => x.Provider == ExternalLoginProviderEnum.Google && x.ProviderKey == identity.Subject)
            .Select(x => x.User)
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            // Creating or linking an account claims an email address, so Google has to have verified it.
            if (!identity.IsEmailVerified) throw new AuthenticationFailedException();

            string email = SignUpService.Normalize(identity.Email);
            user = await context.User.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

            if (user is null)
            {
                if (request.IsSignInOnly && !serviceSignUp.IsOwnerAddress(email)) throw new RegistrationClosedException();

                user = await serviceSignUp.Create(context, appKey, email, null, request.InviteCode, null, true, cancellationToken);
            }
            else
            {
                if (user.IsBanned) throw new AccountBannedException();
                // Anyone can register an address with a password, so linking an unverified one could hand the account to them.
                if (!user.IsEmailVerified) throw new EmailAlreadyInUseException();

                await serviceMembership.Join(context, user, appKey, cancellationToken);
            }

            context.ExternalLogin.Add(new() { Provider = ExternalLoginProviderEnum.Google, ProviderKey = identity.Subject, UserID = user.ID });
        }
        else
        {
            if (user.IsBanned) throw new AccountBannedException();
            await serviceMembership.Join(context, user, appKey, cancellationToken);
        }

        return await Finish(context, transaction, user, appKey, cancellationToken);
    }

    public async Task<ResponseAuthentication> Refresh(string appKey, RequestRefresh request, CancellationToken cancellationToken)
    {
        DateTime now = time.GetUtcNow().UtcDateTime;
        string hash = serviceToken.HashRefreshToken(request.RefreshToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);

        TableRefreshToken? stored = await context.RefreshToken.AsNoTracking().FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (stored is null || stored.AppKey != appKey) throw new AuthenticationFailedException();

        // Tokens are single-use, so one that is revoked, or that another request takes first, means someone has a copy: revoke them all.
        bool isFirstUse = stored.TimeRevoked is null && await context.RefreshToken
            .Where(x => x.ID == stored.ID && x.TimeRevoked == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TimeRevoked, now), cancellationToken) == 1;
        if (!isFirstUse)
        {
            await context.RefreshToken
                .Where(x => x.UserID == stored.UserID && x.TimeRevoked == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.TimeRevoked, now), cancellationToken);
            throw new AuthenticationFailedException();
        }

        TableUser? user = await context.User.FirstOrDefaultAsync(x => x.ID == stored.UserID, cancellationToken);
        if (stored.TimeExpires <= now || user is null || user.IsBanned) throw new AuthenticationFailedException();

        ResponseAuthentication response = issuer.Issue(context, user, appKey);
        await context.SaveChangesAsync(cancellationToken);

        return response;
    }

    /// <summary>Ends one sign-in: its refresh token stops working. One that is unknown or already revoked is left as it is.</summary>
    public async Task SignOut(string appKey, RequestRefresh request, CancellationToken cancellationToken)
    {
        DateTime now = time.GetUtcNow().UtcDateTime;
        string hash = serviceToken.HashRefreshToken(request.RefreshToken);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        await context.RefreshToken
            .Where(x => x.TokenHash == hash && x.AppKey == appKey && x.TimeRevoked == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TimeRevoked, now), cancellationToken);
    }

    private async Task<ResponseAuthentication> Finish(AccountsContext context, IDbContextTransaction transaction, TableUser user, string appKey, CancellationToken cancellationToken)
    {
        ResponseAuthentication response = issuer.Issue(context, user, appKey);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }
}
