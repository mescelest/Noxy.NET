using Noxy.NET.MediaPlayer.Application.Models.Authentication;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IRegistrationGateService
{
    // Decides whether an account for this email may be created, for both doors (email sign-up and first-time Google sign-in). Throws when it may not; it does not consume the invite, the caller does that with the account.
    Task<RegistrationDecision> Admit(IUnitOfWork uow, string normalizedEmail, string? inviteCode, string? setupKey, bool isEmailVerifiedByProvider, CancellationToken cancellationToken = default);
}
