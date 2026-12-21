using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class SudoPasswordSessionTest
{
    private readonly FakePrompts _prompts = new();
    private readonly SecretMasker _masker = new();

    private SudoPasswordSession Session() => new(_prompts, _masker);

    [Fact]
    public async Task FirstCall_AsksOnce_AndRemembers()
    {
        SudoPasswordSession session = Session();

        string first = await session.PasswordFor(false, CancellationToken.None);
        string second = await session.PasswordFor(false, CancellationToken.None);

        Assert.Equal("secret", first);
        Assert.Equal("secret", second);
        Assert.Equal(1, _prompts.PasswordAsks);
        Assert.Equal("••••", _masker.Mask("secret"));
    }

    [Fact]
    public async Task Retry_ForgetsTheMaskAndThrows()
    {
        SudoPasswordSession session = Session();
        await session.PasswordFor(false, CancellationToken.None);

        DeployStepException e = await Assert.ThrowsAsync<DeployStepException>(() => session.PasswordFor(true, CancellationToken.None));

        Assert.Contains("sudo password was not accepted", e.Message);
        Assert.Equal("secret", _masker.Mask("secret"));
        await session.PasswordFor(false, CancellationToken.None);
        Assert.Equal(2, _prompts.PasswordAsks);
    }

    [Fact]
    public async Task Cancelled_Prompt_Throws()
    {
        _prompts.PasswordToGive = null;

        await Assert.ThrowsAsync<DeployStepException>(() => Session().PasswordFor(false, CancellationToken.None));
    }
}
