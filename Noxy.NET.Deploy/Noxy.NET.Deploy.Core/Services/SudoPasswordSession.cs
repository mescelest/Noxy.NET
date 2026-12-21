using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Services;

// The sudo password of this session: asked the first time it is needed, kept in memory only, and masked wherever text is shown.
public class SudoPasswordSession(IPrompts prompts, SecretMasker masker)
{
    private string? _password;

    // isRetry: the server did not accept what was sent. The password is dropped and the run stops, so the next run asks again.
    public async Task<string> PasswordFor(bool isRetry, CancellationToken token)
    {
        if (isRetry)
        {
            if (_password is not null) masker.Remove(_password);
            _password = null;
            throw new DeployStepException("The sudo password was not accepted. Run it again and type the password of the SSH user.");
        }

        if (_password is not null) return _password;

        string? given = await prompts.AskPassword(PasswordReasonEnum.Sudo, token);
        if (string.IsNullOrEmpty(given)) throw new DeployStepException("No password was given.");

        _password = given;
        masker.Add(given);
        return given;
    }
}
