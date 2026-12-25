using System.Security.Cryptography;
using System.Text;

namespace Noxy.NET.Accounts.API.Services;

/// <summary>The header each side of a service's calls proves itself with.</summary>
public static class AppSecret
{
    public const string Header = AccountApiConstants.HeaderAppSecret;

    public static bool Matches(ConfigApp app, string? given)
    {
        // An app without a secret, the login server itself, is never a service that asks.
        return app.Secret.Length > 0 && given is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(app.Secret), Encoding.UTF8.GetBytes(given));
    }
}
