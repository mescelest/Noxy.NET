using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Interfaces;

// Questions only the user can answer, asked in the window.
public interface IPrompts
{
    // A password for the reason given. Null when the user cancels the dialog.
    Task<string?> AskPassword(PasswordReasonEnum reason, CancellationToken token);

    // The server shows this key for the first time. True when the user trusts it.
    Task<bool> ConfirmHostKey(string fingerprintSha256);
}
