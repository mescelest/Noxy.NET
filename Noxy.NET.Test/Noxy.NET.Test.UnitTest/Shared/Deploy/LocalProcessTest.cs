using System.Diagnostics;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class LocalProcessTest
{
    private readonly LocalProcess _process = new();
    private readonly List<LogLine> _lines = [];

    [Fact]
    public async Task Run_StreamsOutputAndGivesTheExitCode()
    {
        int code = await _process.Run("cmd.exe", ["/c", "echo", "hello"], null, _lines.Add, CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Contains(_lines, l => l.Text.Contains("hello", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Run_PathWithSpaceAndHash_IsOneArgument()
    {
        await _process.Run("cmd.exe", ["/c", "echo", @"D:\C# Projects\Noxy.NET"], null, _lines.Add, CancellationToken.None);

        Assert.Contains(_lines, l => l.Text.Contains(@"D:\C# Projects\Noxy.NET", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Run_NonZeroExit() => Assert.Equal(3, await _process.Run("cmd.exe", ["/c", "exit", "3"], null, _lines.Add, CancellationToken.None));

    [Fact]
    public async Task Run_MissingProgram_GivesMinusOneAndAnErrorLine()
    {
        int code = await _process.Run("definitely-not-a-program-xyz", [], null, _lines.Add, CancellationToken.None);

        Assert.Equal(-1, code);
        Assert.Contains(_lines, l => l.Level == LogLevelEnum.Error);
    }

    [Fact]
    public async Task Run_Cancel_EndsPromptly()
    {
        using CancellationTokenSource source = new(TimeSpan.FromMilliseconds(500));
        Stopwatch watch = Stopwatch.StartNew();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _process.Run("cmd.exe", ["/c", "ping", "-n", "30", "127.0.0.1"], null, _lines.Add, source.Token));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"took {watch.Elapsed}");
    }
}
