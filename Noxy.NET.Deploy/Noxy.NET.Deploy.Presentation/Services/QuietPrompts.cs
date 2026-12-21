using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Presentation.Services;

// Answers no to everything without showing anything, and remembers that something was asked.
public class QuietPrompts : IPrompts
{
    public bool WasAsked { get; private set; }

    public Task<string?> AskPassword(PasswordReasonEnum reason, CancellationToken token)
    {
        WasAsked = true;
        return Task.FromResult<string?>(null);
    }

    public Task<bool> ConfirmHostKey(string fingerprintSha256)
    {
        WasAsked = true;
        return Task.FromResult(false);
    }
}
