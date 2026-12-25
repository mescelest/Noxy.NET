using System.Security.Cryptography;
using System.Text;

namespace Noxy.NET.Accounts.API.Services;

/// <summary>Who may get an account, and making it.</summary>
public class SignUpService(MembershipService serviceMembership, IInviteCodeService serviceInviteCode, IOptionsMonitor<ConfigRegistration> configRegistration, TimeProvider time)
{
    public bool IsOwnerAddress(string email)
    {
        return configRegistration.CurrentValue.IsAdministratorEmail(email);
    }

    public static string Normalize(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    // Adds the account with the app's default role to the context; the caller saves, inside a transaction so that a used invite is not lost.
    public async Task<TableUser> Create(AccountsContext context, string appKey, string email, string? passwordHash, string? inviteCode, string? setupKey, bool isEmailVerifiedByProvider, CancellationToken cancellationToken)
    {
        ConfigRegistration config = configRegistration.CurrentValue;
        TableApp app = await context.App.SingleAsync(x => x.Key == appKey, cancellationToken);
        TableUser user = new() { Email = email, PasswordHash = passwordHash, IsEmailVerified = isEmailVerifiedByProvider };

        // An owner is exempt from the mode and the invite, and proves ownership instead: Google has verified the address, otherwise the setup key does.
        if (config.IsAdministratorEmail(email))
        {
            if (!isEmailVerifiedByProvider && !IsSetupKeyCorrect(config, setupKey)) throw new SetupKeyRequiredException();
            user.IsEmailVerified = true;
        }
        else
        {
            switch (serviceMembership.ModeOf(app))
            {
                case RegistrationModeEnum.Open:
                    break;
                case RegistrationModeEnum.InviteOnly:
                    await UseInvite(context, appKey, email, inviteCode, user.ID, cancellationToken);
                    break;
                default:
                    throw new RegistrationClosedException();
            }
        }

        context.User.Add(user);
        await serviceMembership.Give(context, user.ID, appKey, app.DefaultRoleID, cancellationToken);

        return user;
    }

    /// <summary>Marks a waiting invite of this app and address as used by the user. Every way a code can be wrong is the same answer.</summary>
    public async Task UseInvite(AccountsContext context, string appKey, string email, string? inviteCode, Guid userID, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(inviteCode)) throw new InviteRequiredException();

        string hash = serviceInviteCode.Hash(inviteCode);
        DateTime now = time.GetUtcNow().UtcDateTime;

        // One statement, so of two requests with the same code only one gets it.
        int used = await context.Invite
            .Where(x => x.CodeHash == hash && x.AppKey == appKey && x.EmailBound == email && x.UsedByUserID == null && x.TimeRevoked == null && x.TimeExpires > now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedByUserID, userID), cancellationToken);

        if (used == 0) throw new InvalidInviteException();
    }

    private static bool IsSetupKeyCorrect(ConfigRegistration config, string? setupKey)
    {
        if (string.IsNullOrEmpty(config.SetupKey) || string.IsNullOrEmpty(setupKey)) return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(config.SetupKey), Encoding.UTF8.GetBytes(setupKey));
    }
}
