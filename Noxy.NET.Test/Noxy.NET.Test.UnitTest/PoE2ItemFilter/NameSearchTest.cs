using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The name box over a list of the library: what it lets through.
public class NameSearchTest
{
    [Theory]
    [InlineData("", "Anything")]
    [InlineData("   ", "Anything")]
    [InlineData("curr", "Currency")]
    [InlineData("CURR", "Currency")]
    [InlineData(" rency ", "Currency")]
    public void Matches_ATextThatIsInTheName_OrNoText_IsTrue(string text, string name)
    {
        Assert.True(new NameSearch(text).Matches(name));
    }

    [Theory]
    [InlineData("gold", "Currency")]
    [InlineData("x", "")]
    public void Matches_ATextThatIsNotInTheName_IsFalse(string text, string name)
    {
        Assert.False(new NameSearch(text).Matches(name));
    }

    [Fact]
    public void IsEmpty_IsTrueForNoTextAndForSpaces()
    {
        Assert.True(new NameSearch(string.Empty).IsEmpty);
        Assert.True(new NameSearch("  ").IsEmpty);
        Assert.False(new NameSearch("a").IsEmpty);
    }

    [Fact]
    public void Apply_KeepsTheOrderOfWhatMatches()
    {
        string[] list = ["Ring A", "Belt", "Ring B"];

        Assert.Equal(["Ring A", "Ring B"], new NameSearch("ring").Apply(list, x => x));
    }
}
