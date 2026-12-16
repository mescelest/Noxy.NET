using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Shared.Server.Services;

public class RegistrationGateService(IOptionsMonitor<ConfigRegistration> configRegistration, IInviteCodeService serviceInviteCode, IRegistrationPolicy policy, TimeProvider time) : IRegistrationGateService
{
    public async Task<RegistrationDecision> Admit(IAccountUnitOfWork uow, string normalizedEmail, string? inviteCode, string? setupKey, bool isEmailVerifiedByProvider, CancellationToken cancellationToken = default)
    {
        ConfigRegistration config = configRegistration.CurrentValue;

        // An owner is exempt from the mode and the invite, and proves ownership instead: Google has verified the address, otherwise the setup key does.
        if (config.IsAdministratorEmail(normalizedEmail))
        {
            if (isEmailVerifiedByProvider) return new(null, false, null);
            if (!IsSetupKeyCorrect(config, setupKey)) throw new SetupKeyRequiredException();

            return new(null, true, null);
        }

        // A server nobody can ever administer stays closed, whatever was saved.
        RegistrationModeEnum mode = config.HasAdministrator ? await policy.GetMode(uow, cancellationToken) : RegistrationModeEnum.Closed;

        Guid? inviteID = mode switch
        {
            RegistrationModeEnum.Open => null,
            RegistrationModeEnum.InviteOnly => await FindValidInvite(uow, normalizedEmail, inviteCode, cancellationToken),
            _ => throw new RegistrationClosedException()
        };

        return new(inviteID, false, await policy.GetDefaultRoleID(uow, cancellationToken));
    }

    private static bool IsSetupKeyCorrect(ConfigRegistration config, string? setupKey)
    {
        if (string.IsNullOrEmpty(config.SetupKey) || string.IsNullOrEmpty(setupKey)) return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(config.SetupKey), Encoding.UTF8.GetBytes(setupKey));
    }

    // Every way a code can be wrong is the same answer: it must not tell whether the code ever existed.
    private async Task<Guid> FindValidInvite(IAccountUnitOfWork uow, string normalizedEmail, string? inviteCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(inviteCode)) throw new InviteRequiredException();

        EntityInvite? invite = await uow.Invites.FindInviteByCodeHash(serviceInviteCode.Hash(inviteCode), cancellationToken);
        if (invite is null || invite.StatusAt(time.GetUtcNow().UtcDateTime) != InviteStatusEnum.Waiting || !string.Equals(invite.EmailBound, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidInviteException();
        }

        return invite.ID;
    }
}
