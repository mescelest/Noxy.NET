using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class ServiceNameTest
{
    [Fact]
    public void Validate_AcceptsMediaplayer() => Assert.Equal("mediaplayer", ServiceName.Validate("mediaplayer"));

    [Theory]
    [InlineData("my service")]
    [InlineData("a;b")]
    [InlineData("a'b")]
    [InlineData("")]
    [InlineData("-x")]
    public void Validate_Rejects(string value) => Assert.Throws<ArgumentException>(() => ServiceName.Validate(value));
}
