using Fluxor;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Presentation.Features.Prompt;

// A question to the user that a run waits for. The dialogs show it; PromptService hands the answer back to the run.
[FeatureState]
public record PromptState
{
    // The reason a password is wanted, while one is.
    public PasswordReasonEnum? PasswordReason { get; init; }

    // The fingerprint of a host key to confirm, while there is one.
    public string? HostKeyFingerprint { get; init; }
}

public record PromptPasswordAskedAction(PasswordReasonEnum Reason);
public record PromptPasswordAnsweredAction;
public record PromptHostKeyAskedAction(string Fingerprint);
public record PromptHostKeyAnsweredAction;

public static class PromptReducers
{
    [ReducerMethod]
    public static PromptState ReducePasswordAsked(PromptState state, PromptPasswordAskedAction action) => state with { PasswordReason = action.Reason };

    [ReducerMethod]
    public static PromptState ReducePasswordAnswered(PromptState state, PromptPasswordAnsweredAction action) => state with { PasswordReason = null };

    [ReducerMethod]
    public static PromptState ReduceHostKeyAsked(PromptState state, PromptHostKeyAskedAction action) => state with { HostKeyFingerprint = action.Fingerprint };

    [ReducerMethod]
    public static PromptState ReduceHostKeyAnswered(PromptState state, PromptHostKeyAnsweredAction action) => state with { HostKeyFingerprint = null };
}
