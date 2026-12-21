using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Test.Shared.Deploy.Fakes;

public class FakePrompts : IPrompts
{
    public string? PasswordToGive { get; set; } = "secret";
    public bool TrustHostKey { get; set; } = true;
    public int PasswordAsks { get; private set; }
    public List<string> HostKeyAsks { get; } = [];

    public Task<string?> AskPassword(PasswordReasonEnum reason, CancellationToken token)
    {
        PasswordAsks++;
        return Task.FromResult(PasswordToGive);
    }

    public Task<bool> ConfirmHostKey(string fingerprintSha256)
    {
        HostKeyAsks.Add(fingerprintSha256);
        return Task.FromResult(TrustHostKey);
    }
}
