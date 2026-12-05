using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ServerAddressCheckTest
{
    private readonly FakeAuthApiClient _clientAuthApi = new(new FakeTimeProvider());
    private readonly ServerAddressCheck _check;

    public ServerAddressCheckTest()
    {
        _check = new(_clientAuthApi);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("music.example.com")]
    [InlineData("ftp://music.example.com")]
    [InlineData("https://music.example.com/?a=b")]
    public async Task Check_EmptyOrNotAnAddress_IsInvalid_WithoutAskingTheServer(string? text)
    {
        Assert.Equal(ServerAddressStateEnum.Invalid, await _check.Check(text, Token));
        Assert.Empty(_clientAuthApi.ProbeAddressList);
    }

    [Fact]
    public async Task Check_ServerAnswers_IsReachable()
    {
        _clientAuthApi.ProbeResult = true;

        Assert.Equal(ServerAddressStateEnum.Reachable, await _check.Check("https://music.example.com", Token));
    }

    [Fact]
    public async Task Check_NoServerAnswers_IsUnreachable()
    {
        _clientAuthApi.ProbeResult = false;

        Assert.Equal(ServerAddressStateEnum.Unreachable, await _check.Check("https://music.example.com", Token));
    }

    [Fact]
    public async Task Check_AsksTheNormalisedAddress()
    {
        await _check.Check(" HTTPS://Music.Example.com/ ", Token);

        Assert.Equal(["https://music.example.com"], _clientAuthApi.ProbeAddressList);
    }

    [Fact]
    public async Task Check_CancelledWhileWaiting_ReturnsNull_SoANewerCheckIsNotOverwritten()
    {
        TaskCompletionSource gate = new();
        _clientAuthApi.ProbeGate = gate.Task;
        using CancellationTokenSource source = new();

        Task<ServerAddressStateEnum?> older = _check.Check("https://old.example", source.Token);
        await source.CancelAsync();
        gate.SetResult();

        Assert.Null(await older);
    }
}
