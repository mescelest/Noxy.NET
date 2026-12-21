using Fluxor;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Presentation.Features.Prompt;

namespace Noxy.NET.Deploy.Presentation.Services;

// Asks the user through the dialogs that bind to PromptState, and waits for the answer. One question of each kind at a time, as a run is one at a time.
public class PromptService(IDispatcher dispatcher) : IPrompts
{
    private TaskCompletionSource<string?>? _password;
    private TaskCompletionSource<bool>? _hostKey;

    public async Task<string?> AskPassword(PasswordReasonEnum reason, CancellationToken token)
    {
        TaskCompletionSource<string?> source = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _password = source;
        dispatcher.Dispatch(new PromptPasswordAskedAction(reason));
        await using CancellationTokenRegistration _ = token.Register(() => AnswerPassword(null));
        return await source.Task;
    }

    public async Task<bool> ConfirmHostKey(string fingerprintSha256)
    {
        TaskCompletionSource<bool> source = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _hostKey = source;
        dispatcher.Dispatch(new PromptHostKeyAskedAction(fingerprintSha256));
        return await source.Task;
    }

    // Called by the password dialog: the password, or null when it was cancelled.
    public void AnswerPassword(string? password)
    {
        TaskCompletionSource<string?>? source = _password;
        _password = null;
        dispatcher.Dispatch(new PromptPasswordAnsweredAction());
        source?.TrySetResult(password);
    }

    // Called by the host key dialog.
    public void AnswerHostKey(bool isTrusted)
    {
        TaskCompletionSource<bool>? source = _hostKey;
        _hostKey = null;
        dispatcher.Dispatch(new PromptHostKeyAnsweredAction());
        source?.TrySetResult(isTrusted);
    }
}
