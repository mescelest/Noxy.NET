using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The "3 rules" of a group card and a block row.
public class CountTextTest
{
    [Theory]
    [InlineData(0, "rule", "0 rules")]
    [InlineData(1, "rule", "1 rule")]
    [InlineData(2, "rule", "2 rules")]
    [InlineData(1, "base type", "1 base type")]
    [InlineData(12, "base type", "12 base types")]
    [InlineData(0, "block", "0 blocks")]
    public void Of_PutsAnSOnEveryCountButOne(int count, string singular, string expected)
    {
        Assert.Equal(expected, CountText.Of(count, singular));
    }
}
