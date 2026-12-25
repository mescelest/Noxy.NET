using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Noxy.NET.Accounts.API.Services;

/// <summary>The tokens of a sign-in. Each is for one app: the access token by its audience, the refresh token by its row.</summary>
public class TokenIssuer(IOptions<ConfigJwt> configJwt, ITokenService serviceToken, TimeProvider time)
{
    private JsonWebTokenHandler Handler { get; } = new();

    // Adds the refresh token to the context; the caller saves.
    public ResponseAuthentication Issue(AccountsContext context, TableUser user, string appKey)
    {
        ConfigJwt config = configJwt.Value;
        DateTime now = time.GetUtcNow().UtcDateTime;

        string accessToken = Handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new(
            [
                new(JwtRegisteredClaimNames.Sub, user.ID.ToString()),
                new(JwtRegisteredClaimNames.Email, user.Email),
                new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
            ]),
            Issuer = config.Issuer,
            Audience = appKey,
            NotBefore = now,
            Expires = now.AddMinutes(config.AccessTokenMinutes),
            SigningCredentials = new(config.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
        });

        RefreshToken refreshToken = serviceToken.CreateRefreshToken();
        context.RefreshToken.Add(new() { UserID = user.ID, AppKey = appKey, TokenHash = refreshToken.Hash, TimeExpires = refreshToken.TimeExpires });

        return new() { AccessToken = accessToken, RefreshToken = refreshToken.Token };
    }

    /// <summary>The user a good token of this app is for; null for any other token.</summary>
    public async Task<Guid?> Read(string? accessToken, string appKey)
    {
        if (string.IsNullOrWhiteSpace(accessToken)) return null;

        TokenValidationParameters parameters = Validation(configJwt.Value);
        parameters.ValidAudience = appKey;
        TokenValidationResult result = await Handler.ValidateTokenAsync(accessToken, parameters);

        return result.IsValid && Guid.TryParse(result.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out Guid userID) ? userID : null;
    }

    public static TokenValidationParameters Validation(ConfigJwt config)
    {
        return new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = config.Issuer,
            IssuerSigningKey = config.CreateSigningKey(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }
}
