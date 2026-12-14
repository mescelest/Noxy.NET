using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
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

    [Theory]
    [InlineData("http://192.168.1.210:5000", "http://192.168.1.210:5000")]
    [InlineData("https://192.168.1.210:5000", "https://192.168.1.210:5000")]
    [InlineData("https://192.168.1.210:5000", "https://192.168.1.210:5000,http://192.168.1.210:5000")]
    public async Task Find_TakesTheAddressThatAnswers_HttpsFirst(string expected, string answering)
    {
        _clientAuthApi.ProbeReachableSet = [.. answering.Split(',')];

        Assert.Equal(new(ServerAddressStateEnum.Reachable, expected), await _check.Find("192.168.1.210:5000", Token));
    }

    [Fact]
    public async Task Find_NothingAnswers_IsUnreachable_WithTheHttpsAddress()
    {
        _clientAuthApi.ProbeResult = false;

        Assert.Equal(new(ServerAddressStateEnum.Unreachable, "https://192.168.1.210:5000"), await _check.Find("192.168.1.210:5000", Token));
    }

    [Fact]
    public async Task Find_NotAnAddress_IsInvalid_WithoutAskingTheServer()
    {
        Assert.Equal(new(ServerAddressStateEnum.Invalid, null), await _check.Find("my server", Token));
        Assert.Empty(_clientAuthApi.ProbeAddressList);
    }

    [Fact]
    public async Task Find_CancelledWhileWaiting_ReturnsNull()
    {
        TaskCompletionSource gate = new();
        _clientAuthApi.ProbeGate = gate.Task;
        using CancellationTokenSource source = new();

        Task<ServerAddressResult?> older = _check.Find("192.168.1.210", source.Token);
        await source.CancelAsync();
        gate.SetResult();

        Assert.Null(await older);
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
