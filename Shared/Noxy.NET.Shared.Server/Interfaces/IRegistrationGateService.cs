namespace Noxy.NET.Shared.Server.Interfaces;

public interface IRegistrationGateService
{
    // Decides whether an account for this email may be created, for both doors (email sign-up and first-time Google sign-in). Throws when it may not; it does not consume the invite, the caller does that with the account.
    Task<RegistrationDecision> Admit(IAccountUnitOfWork uow, string normalizedEmail, string? inviteCode, string? setupKey, bool isEmailVerifiedByProvider, CancellationToken cancellationToken = default);
}
