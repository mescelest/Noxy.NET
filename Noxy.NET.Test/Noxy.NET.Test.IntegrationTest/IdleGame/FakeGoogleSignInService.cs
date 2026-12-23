using System.Buffers.Text;
using System.Text;
using Noxy.NET.Shared.Interfaces;

namespace Noxy.NET.Test.IdleGame;

// Stands in for the browser: the token it hands out names the address, as Google's does. Null is a closed browser.
public sealed class FakeGoogleSignInService : IGoogleSignInService
{
    public string? Email { get; set; }

    public Task<string?> GetIdToken(CancellationToken cancellationToken)
    {
        if (Email is null) return Task.FromResult<string?>(null);

        string payload = Base64Url.EncodeToString(Encoding.UTF8.GetBytes($$"""{"email":"{{Email}}"}"""));

        return Task.FromResult<string?>($"header.{payload}.signature");
    }
}
