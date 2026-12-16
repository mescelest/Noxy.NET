namespace Noxy.NET.Shared.Server.Handlers;

public class HandlerAuthenticationSignInGoogle(IAccountUnitOfWorkFactory factoryUnitOfWork, IGoogleTokenService serviceGoogleToken, ITokenService serviceToken, IRegistrationGateService serviceRegistrationGate, TimeProvider time)
    : BaseHandlerAuthentication<CommandAuthenticationSignInGoogle>(factoryUnitOfWork, serviceToken)
{
    public override async ValueTask<ResponseAuthentication> Handle(CommandAuthenticationSignInGoogle command, CancellationToken cancellationToken)
    {
        GoogleIdentity identity = await serviceGoogleToken.Validate(command.IdToken);

        await using IAccountUnitOfWork uow = FactoryUnitOfWork.Create();

        // Google's user ID is the identity, not the email: emails can change, and can be reused by someone else.
        EntityExternalLogin? login = await uow.Authentication.FindExternalLogin(ExternalLoginProviderEnum.Google, identity.Subject, cancellationToken);

        EntityUser user;
        if (login is not null)
        {
            user = await uow.Authentication.FindUserByID(login.UserID, cancellationToken) ?? throw new AuthenticationFailedException();
            EnsureActive(user);
        }
        else
        {
            // First time with this Google account. Creating or linking an account claims an email address,
            // so Google has to have verified that address.
            if (!identity.IsEmailVerified)
            {
                throw new AuthenticationFailedException();
            }

            string email = NormalizeEmail(identity.Email);
            EntityUser? existing = await uow.Authentication.FindUserByEmail(email, cancellationToken);

            if (existing is null)
            {
                // Creating an account is the one thing the registration mode gates; signing in and linking below are not.
                RegistrationDecision decision = await serviceRegistrationGate.Admit(uow, email, command.InviteCode, null, true, cancellationToken);

                user = new() { Email = email, IsEmailVerified = true, RoleID = decision.RoleID, InviteID = decision.InviteID };
                user.ExternalLoginList.Add(new() { Provider = ExternalLoginProviderEnum.Google, ProviderKey = identity.Subject, UserID = user.ID });
                uow.Authentication.AddUser(user);

                // Of two sign-ins with the same code, the one that loses here makes no account.
                if (decision.InviteID is { } inviteID && !await uow.Invites.TryConsumeInvite(inviteID, user.ID, time.GetUtcNow().UtcDateTime, cancellationToken))
                {
                    throw new InvalidInviteException();
                }
            }
            else if (existing.State != UserStateEnum.Active)
            {
                // A removed account stays banned, also from a new Google login.
                throw new AccountBannedException();
            }
            else if (existing.IsEmailVerified)
            {
                // Both sides have proven they own the address, so it's safe to attach Google to the existing account.
                user = existing;
                uow.Authentication.AddExternalLogin(new() { Provider = ExternalLoginProviderEnum.Google, ProviderKey = identity.Subject, UserID = user.ID });
            }
            else
            {
                // The existing account's email was never verified (anyone can register an address with a password),
                // so linking could hand the account to whoever registered it first.
                throw new EmailAlreadyInUseException();
            }
        }

        ResponseAuthentication response = CreateTokenResponse(uow, user);

        await uow.Commit(cancellationToken);
        return response;
    }

    private static void EnsureActive(EntityUser user)
    {
        if (user.State != UserStateEnum.Active) throw new AccountBannedException();
    }
}
