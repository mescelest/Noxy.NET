using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class ShellQuoteTest
{
    [Fact]
    public void Of_PathWithSpaces() => Assert.Equal("'/opt/my app'", ShellQuote.Of("/opt/my app"));

    [Fact]
    public void Of_EmbeddedQuote() => Assert.Equal("'a'\\''b'", ShellQuote.Of("a'b"));
}
