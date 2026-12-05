using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Services;

public class RegistrationGateService(IOptionsMonitor<ConfigRegistration> configRegistration, IInviteCodeService serviceInviteCode, TimeProvider time) : IRegistrationGateService
{
    public async Task<RegistrationDecision> Admit(IUnitOfWork uow, string normalizedEmail, string? inviteCode, string? setupKey, bool isEmailVerifiedByProvider, CancellationToken cancellationToken = default)
    {
        ConfigRegistration config = configRegistration.CurrentValue;

        // An owner is exempt from the mode and the invite, and proves ownership instead: Google has verified the address, otherwise the setup key does.
        if (config.IsAdministratorEmail(normalizedEmail))
        {
            if (isEmailVerifiedByProvider) return new(null, false, null);
            if (!IsSetupKeyCorrect(config, setupKey)) throw new SetupKeyRequiredException();

            return new(null, true, null);
        }

        EntityServerSetting setting = await uow.Admin.GetServerSetting(cancellationToken);

        // A server nobody can ever administer stays closed, whatever was saved.
        RegistrationModeEnum mode = config.HasAdministrator ? setting.RegistrationMode : RegistrationModeEnum.Closed;

        Guid? inviteID = mode switch
        {
            RegistrationModeEnum.Open => null,
            RegistrationModeEnum.InviteOnly => await FindValidInvite(uow, normalizedEmail, inviteCode, cancellationToken),
            _ => throw new RegistrationClosedException()
        };

        return new(inviteID, false, await FindDefaultRole(uow, setting, cancellationToken));
    }

    private static bool IsSetupKeyCorrect(ConfigRegistration config, string? setupKey)
    {
        if (string.IsNullOrEmpty(config.SetupKey) || string.IsNullOrEmpty(setupKey)) return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(config.SetupKey), Encoding.UTF8.GetBytes(setupKey));
    }

    // Every way a code can be wrong is the same answer: it must not tell whether the code ever existed.
    private async Task<Guid> FindValidInvite(IUnitOfWork uow, string normalizedEmail, string? inviteCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(inviteCode)) throw new InviteRequiredException();

        EntityInvite? invite = await uow.Admin.FindInviteByCodeHash(serviceInviteCode.Hash(inviteCode), cancellationToken);
        if (invite is null || invite.StatusAt(time.GetUtcNow().UtcDateTime) != InviteStatusEnum.Waiting || !string.Equals(invite.EmailBound, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidInviteException();
        }

        return invite.ID;
    }

    private static async Task<Guid?> FindDefaultRole(IUnitOfWork uow, EntityServerSetting setting, CancellationToken cancellationToken)
    {
        if (setting.DefaultRoleID is null) return null;

        EntityRole? role = await uow.Admin.FindRole(setting.DefaultRoleID.Value, cancellationToken);
        return role?.ID;
    }
}
