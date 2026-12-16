namespace Noxy.NET.Shared.Server.Handlers;

public class HandlerAuthenticationSignUp(IAccountUnitOfWorkFactory factoryUnitOfWork, IPasswordHashService servicePasswordHash, ITokenService serviceToken, IRegistrationGateService serviceRegistrationGate, TimeProvider time)
    : BaseHandlerAuthentication<CommandAuthenticationSignUp>(factoryUnitOfWork, serviceToken)
{
    public override async ValueTask<ResponseAuthentication> Handle(CommandAuthenticationSignUp command, CancellationToken cancellationToken)
    {
        await using IAccountUnitOfWork uow = FactoryUnitOfWork.Create();

        string email = NormalizeEmail(command.Email);

        // A removed account keeps its row, so its email can never be used to sign up again.
        EntityUser? existing = await uow.Authentication.FindUserByEmail(email, cancellationToken);
        if (existing is not null)
        {
            throw existing.State == UserStateEnum.Active ? new EmailAlreadyInUseException() : new AccountBannedException();
        }

        RegistrationDecision decision = await serviceRegistrationGate.Admit(uow, email, command.InviteCode, command.SetupKey, false, cancellationToken);

        EntityUser user = new()
        {
            Email = email,
            PasswordHash = servicePasswordHash.Hash(command.Password),
            IsEmailVerified = decision.MarkEmailVerified,
            RoleID = decision.RoleID,
            InviteID = decision.InviteID
        };
        uow.Authentication.AddUser(user);

        // Of two sign-ups with the same code, the one that loses here makes no account.
        if (decision.InviteID is { } inviteID && !await uow.Invites.TryConsumeInvite(inviteID, user.ID, time.GetUtcNow().UtcDateTime, cancellationToken))
        {
            throw new InvalidInviteException();
        }

        ResponseAuthentication response = CreateTokenResponse(uow, user);

        await uow.Commit(cancellationToken);
        return response;
    }
}
