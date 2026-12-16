using Mediator;

namespace Noxy.NET.Shared.Server.Handlers;

public abstract class BaseHandlerAuthentication<TCommand>(IAccountUnitOfWorkFactory factoryUnitOfWork, ITokenService serviceToken) : ICommandHandler<TCommand, ResponseAuthentication> where TCommand : ICommand<ResponseAuthentication>
{
    protected IAccountUnitOfWorkFactory FactoryUnitOfWork { get; } = factoryUnitOfWork;

    protected ITokenService ServiceToken { get; } = serviceToken;

    public abstract ValueTask<ResponseAuthentication> Handle(TCommand command, CancellationToken cancellationToken);

    protected ResponseAuthentication CreateTokenResponse(IAccountUnitOfWork uow, EntityUser user)
    {
        AccessToken accessToken = ServiceToken.CreateAccessToken(user);
        RefreshToken refreshToken = ServiceToken.CreateRefreshToken();

        uow.Authentication.AddRefreshToken(new()
        {
            UserID = user.ID,
            TokenHash = refreshToken.Hash,
            TimeExpires = refreshToken.TimeExpires
        });

        return new()
        {
            AccessToken = accessToken.Token,
            RefreshToken = refreshToken.Token
        };
    }

    protected static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
