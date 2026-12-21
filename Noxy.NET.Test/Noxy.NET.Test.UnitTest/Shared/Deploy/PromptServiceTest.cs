using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Presentation.Features.Prompt;
using Noxy.NET.Deploy.Presentation.Services;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class PromptServiceTest
{
    private readonly FakeDispatcher _dispatcher = new();

    [Fact]
    public async Task AskPassword_WaitsForTheAnswer()
    {
        PromptService service = new(_dispatcher);

        Task<string?> asking = service.AskPassword(PasswordReasonEnum.Sudo, CancellationToken.None);
        Assert.False(asking.IsCompleted);
        Assert.Contains(_dispatcher.DispatchedList, a => a is PromptPasswordAskedAction { Reason: PasswordReasonEnum.Sudo });

        service.AnswerPassword("pw");

        Assert.Equal("pw", await asking);
        Assert.Contains(_dispatcher.DispatchedList, a => a is PromptPasswordAnsweredAction);
    }

    [Fact]
    public async Task AskPassword_CancelledToken_GivesNull()
    {
        PromptService service = new(_dispatcher);
        using CancellationTokenSource source = new();

        Task<string?> asking = service.AskPassword(PasswordReasonEnum.Login, source.Token);
        await source.CancelAsync();

        Assert.Null(await asking);
    }

    [Fact]
    public async Task ConfirmHostKey_ReturnsTheAnswer()
    {
        PromptService service = new(_dispatcher);

        Task<bool> asking = service.ConfirmHostKey("SHA256:abc");
        service.AnswerHostKey(true);

        Assert.True(await asking);
        Assert.Contains(_dispatcher.DispatchedList, a => a is PromptHostKeyAskedAction { Fingerprint: "SHA256:abc" });
    }

    [Fact]
    public void Reducers_SetAndClearTheQuestion()
    {
        PromptState state = PromptReducers.ReducePasswordAsked(new(), new(PasswordReasonEnum.Sudo));
        Assert.Equal(PasswordReasonEnum.Sudo, state.PasswordReason);
        Assert.Null(PromptReducers.ReducePasswordAnswered(state, new()).PasswordReason);

        state = PromptReducers.ReduceHostKeyAsked(new(), new("SHA256:x"));
        Assert.Equal("SHA256:x", state.HostKeyFingerprint);
        Assert.Null(PromptReducers.ReduceHostKeyAnswered(state, new()).HostKeyFingerprint);
    }
}
