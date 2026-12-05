using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ServerNameTest
{
    [Theory]
    [InlineData("https://music.example.com", "music.example.com")]
    [InlineData("https://music.example.com/", "music.example.com")]
    [InlineData("http://192.0.2.10:5000", "192.0.2.10:5000")]
    [InlineData("https://server.example:8443", "server.example:8443")]
    public void Of_GivesTheHost_WithThePortOnlyWhenItIsNotTheStandardOne(string address, string expected)
    {
        Assert.Equal(expected, ServerName.Of(address)?.Text);
    }

    [Theory]
    [InlineData("https://server.example:443")]
    [InlineData("http://server.example:80")]
    public void Of_LeavesOutTheStandardPortOfTheScheme(string address)
    {
        Assert.Equal("server.example", ServerName.Of(address)?.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not an address")]
    [InlineData("music.example.com")]
    public void Of_NoAddressOrNoAbsoluteOne_GivesNull(string? address)
    {
        Assert.Null(ServerName.Of(address));
    }
}
