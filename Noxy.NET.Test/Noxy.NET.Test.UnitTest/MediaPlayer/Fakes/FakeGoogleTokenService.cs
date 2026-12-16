using Noxy.NET.Shared.Server.Exceptions;
using Noxy.NET.Shared.Server.Interfaces;
using Noxy.NET.Shared.Server.Models;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeGoogleTokenService : IGoogleTokenService
{
    private readonly Dictionary<string, GoogleIdentity> _identities = [];

    public void Register(string idToken, GoogleIdentity identity)
    {
        _identities[idToken] = identity;
    }

    public Task<GoogleIdentity> Validate(string idToken)
    {
        return _identities.TryGetValue(idToken, out GoogleIdentity? identity) ? Task.FromResult(identity) : throw new AuthenticationFailedException();
    }
}
