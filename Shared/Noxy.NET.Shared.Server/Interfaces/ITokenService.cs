namespace Noxy.NET.Server.Interfaces;

public interface ITokenService
{
    AccessToken CreateAccessToken(EntityUser user);
    RefreshToken CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
