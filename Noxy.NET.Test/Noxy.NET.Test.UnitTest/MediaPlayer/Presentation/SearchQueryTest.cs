using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SearchQueryTest
{
    [Fact]
    public void Rank_NameStartsWithQuery_IsZero()
    {
        Assert.Equal(0, SearchQuery.Parse("moon").Rank("Moonlight Sonata", null));
    }

    [Fact]
    public void Rank_NameContainsAllWords_IsOne()
    {
        Assert.Equal(1, SearchQuery.Parse("sonata moon").Rank("Moonlight Sonata", null));
    }

    [Fact]
    public void Rank_WordInDetail_IsTwo()
    {
        Assert.Equal(2, SearchQuery.Parse("moon sinatra").Rank("Blue Moon", "Sinatra"));
    }

    [Fact]
    public void Rank_NoMatch_IsNull()
    {
        Assert.Null(SearchQuery.Parse("xyz").Rank("Blue Moon", "Sinatra"));
    }

    [Fact]
    public void Rank_IgnoresCaseAndAccents()
    {
        Assert.Equal(0, SearchQuery.Parse("beyonce").Rank("Beyoncé", null));
        Assert.Equal(0, SearchQuery.Parse("BEYONCÉ").Rank("beyonce", null));
    }

    [Fact]
    public void Parse_BlankOrSpaces_IsBlank()
    {
        Assert.True(SearchQuery.Parse(null).IsBlank);
        Assert.True(SearchQuery.Parse("").IsBlank);
        Assert.True(SearchQuery.Parse("   ").IsBlank);
    }

    [Fact]
    public void Rank_BlankQuery_IsNull()
    {
        Assert.Null(SearchQuery.Parse("  ").Rank("Anything", null));
    }

    [Fact]
    public void Rank_RegexCharacters_AreLiteral()
    {
        Assert.Equal(1, SearchQuery.Parse("(").Rank("a (live)", null));
        Assert.Null(SearchQuery.Parse("[").Rank("a (live)", null));
        Assert.Null(SearchQuery.Parse("\\").Rank("a (live)", null));
    }
}
