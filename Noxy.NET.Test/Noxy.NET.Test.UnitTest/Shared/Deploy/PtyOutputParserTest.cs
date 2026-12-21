using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class PtyOutputParserTest
{
    private const string Sentinel = "__DONE_1_";

    [Fact]
    public void Feed_SplitsLinesAcrossChunks()
    {
        PtyOutputParser parser = new(Sentinel);

        List<ParsedItem> first = parser.Feed("one\ntw");
        List<ParsedItem> second = parser.Feed("o\nthree\n");

        Assert.Equal(["one"], first.Select(i => i.Text));
        Assert.Equal(["two", "three"], second.Select(i => i.Text));
        Assert.All(first.Concat(second), i => Assert.Equal(ParsedKindEnum.Line, i.Kind));
    }

    [Fact]
    public void Feed_StripsAnsiAndCarriageReturns()
    {
        PtyOutputParser parser = new(Sentinel);

        List<ParsedItem> items = parser.Feed("\u001b[32mgreen\u001b[0m text\r\n\u001b]0;title\u0007next\r\n");

        Assert.Equal(["green text", "next"], items.Select(i => i.Text));
    }

    [Fact]
    public void Feed_FindsExitCodeFromSentinel()
    {
        PtyOutputParser parser = new(Sentinel);

        ParsedItem item = Assert.Single(parser.Feed($"{Sentinel}3\n"));

        Assert.Equal(ParsedKindEnum.Exit, item.Kind);
        Assert.Equal(3, item.ExitCode);
    }

    [Fact]
    public void Feed_FindsExitCode_WhenTheSentinelIsSplitAcrossChunks()
    {
        PtyOutputParser parser = new(Sentinel);

        List<ParsedItem> items = [.. parser.Feed("__DONE"), .. parser.Feed("_1_0"), .. parser.Feed("\r\n")];

        Assert.Equal(0, Assert.Single(items).ExitCode);
    }

    [Fact]
    public void Feed_DetectsSudoPromptWithoutNewline()
    {
        PtyOutputParser parser = new(Sentinel);

        List<ParsedItem> items = parser.Feed("before\n[sudo] password for pi: ");

        Assert.Equal([ParsedKindEnum.Line, ParsedKindEnum.SudoPrompt], items.Select(i => i.Kind));
        Assert.Empty(parser.Feed("\n"));
    }

    [Fact]
    public void Feed_FlagsTheSorryLineAsAWrongPassword()
    {
        PtyOutputParser parser = new(Sentinel);

        ParsedItem item = Assert.Single(parser.Feed("Sorry, try again.\n"));

        Assert.Equal(ParsedKindEnum.WrongPassword, item.Kind);
    }

    [Fact]
    public void Feed_HidesTheEchoedCommand()
    {
        PtyOutputParser parser = new(Sentinel);

        List<ParsedItem> items = parser.Feed($"pi@host:~$ ls -l; echo {Sentinel}$?\nfile.txt\n{Sentinel}0\n");

        Assert.Equal(["file.txt"], items.Where(i => i.Kind == ParsedKindEnum.Line).Select(i => i.Text));
        Assert.Equal(0, items.Single(i => i.Kind == ParsedKindEnum.Exit).ExitCode);
    }
}
