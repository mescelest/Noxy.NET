using System.Buffers.Text;
using System.Text.Json;

namespace Noxy.NET.Test.IdleGame;

// Takes the fake sign-in's token at its word; Google's own checking is the shared library's to test.
public sealed class FakeGoogleTokenService : IGoogleTokenService
{
    public Task<GoogleIdentity> Validate(string idToken)
    {
        using JsonDocument payload = JsonDocument.Parse(Base64Url.DecodeFromChars(idToken.Split('.')[1]));
        string email = payload.RootElement.GetProperty("email").GetString()!;

        return Task.FromResult(new GoogleIdentity(email, email, true));
    }
}
