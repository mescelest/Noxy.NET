using Noxy.NET.MediaPlayer.Application.Models.Lyrics;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class LrcDocumentRawTest
{
    [Fact]
    public void ParseRaw_KeepsTheStampsAsWritten_AndIgnoresTheOffset()
    {
        LrcDocument document = LrcDocument.Parse("[offset:500]\n[00:01.00]x", false);

        Assert.Equal(TimeSpan.FromSeconds(1), Assert.Single(document.LineList).Start);
    }

    [Fact]
    public void ParseRaw_KeepsTheLinesInTheOrderOfTheFile_AndTheStampsOfARowInTheOrderWritten()
    {
        LrcDocument document = LrcDocument.Parse("[00:05.00]late\n[00:01.00]first\n[00:09.00][00:02.00]twice", false);

        Assert.Equal(["late", "first", "twice", "twice"], document.LineList.Select(x => x.Text));
        Assert.Equal([5.0, 1.0, 9.0, 2.0], document.LineList.Select(x => x.Start!.Value.TotalSeconds));
    }

    [Fact]
    public void Parse_Default_StillAppliesTheOffsetAndSorts()
    {
        LrcDocument document = LrcDocument.Parse("[offset:500]\n[00:05.00]late\n[00:01.00]first");

        Assert.Equal(["first", "late"], document.LineList.Select(x => x.Text));
        Assert.Equal(TimeSpan.FromSeconds(0.5), document.LineList[0].Start);
    }

    [Fact]
    public void HeaderList_KeepsTheOrder_TheKnownAndTheUnknownHeaders()
    {
        LrcDocument document = LrcDocument.Parse("[ve:1]\n[re:Editor]\n[zz:other]\n[ti:Title]\n[00:01.00]x", false);

        Assert.Equal([("ve", "1"), ("re", "Editor"), ("zz", "other"), ("ti", "Title")], document.HeaderList.Select(x => (x.Name, x.Value)));
        Assert.Equal("Title", document.Title);
    }

    [Fact]
    public void AnUnknownBracketAfterTheFirstLine_IsText_NotAHeader()
    {
        LrcDocument document = LrcDocument.Parse("[00:01.00]one\n[zz:other]\n[Chorus: x]", false);

        Assert.Empty(document.HeaderList);
        Assert.Equal(["one", "[zz:other]", "[Chorus: x]"], document.LineList.Select(x => x.Text));
    }

    [Fact]
    public void AnUnknownBracketWithACapitalAtTheTop_IsText_NotAHeader()
    {
        LrcDocument document = LrcDocument.Parse("[Chorus: x]\nwords", false);

        Assert.Empty(document.HeaderList);
        Assert.Equal(["[Chorus: x]", "words"], document.LineList.Select(x => x.Text));
    }

    [Fact]
    public void RoundTrip_ParseWriteParse_GivesTheSameHeadersAndRawLines_AlsoWithAnOffset()
    {
        string text = "[ve:1]\n[ti:Title]\n[ar:Artist]\n[offset:300]\n[00:01.50]one\n[00:03.00]two\nnote\n[01:02.03]three";
        LrcDocument first = LrcDocument.Parse(text, false);

        LrcDocument second = LrcDocument.Parse(first.ToText(), false);

        Assert.Equal(first.HeaderList, second.HeaderList);
        Assert.Equal(first.LineList, second.LineList);
        Assert.Contains("[offset:300]", first.ToText());
        Assert.Equal(TimeSpan.FromSeconds(1.5), second.LineList[0].Start);
    }

    [Fact]
    public void ToText_WritesTheHeadersThenTheLines_WithStampsOfTheFormMmSsXx()
    {
        LrcDocument document = LrcDocument.Create([new("ti", "T"), new("ar", "A")], [new(TimeSpan.FromSeconds(75.5), "one"), new(null, "bare"), new(TimeSpan.Zero, "zero")]);

        Assert.Equal("[ti:T]\n[ar:A]\n[01:15.50]one\nbare\n[00:00.00]zero", document.ToText());
    }

    [Fact]
    public void ToText_OmitsEmptyHeaders()
    {
        LrcDocument document = LrcDocument.Create([new("ti", "T"), new("ar", ""), new("al", "  ")], [new(TimeSpan.FromSeconds(1), "x")]);

        Assert.Equal("[ti:T]\n[00:01.00]x", document.ToText());
    }

    [Fact]
    public void ToText_NoTimedLine_IsPlainText_WithItsHeaders()
    {
        LrcDocument document = LrcDocument.Create([new("ti", "T")], [new(null, "one"), new(null, ""), new(null, "two")]);

        Assert.Equal("[ti:T]\none\n\ntwo", document.ToText());
        Assert.False(document.IsTimed);
    }

    [Fact]
    public void Create_KeepsTheGivenLineOrder_AndDoesNotSort()
    {
        LrcDocument document = LrcDocument.Create([], [new(TimeSpan.FromSeconds(9), "late"), new(TimeSpan.FromSeconds(1), "early")]);

        Assert.Equal(["late", "early"], document.LineList.Select(x => x.Text));
        Assert.Equal("[00:09.00]late\n[00:01.00]early", document.ToText());
    }

    [Fact]
    public void ToText_RoundsToHundredths_AndNeverWritesMoreThan99Minutes()
    {
        LrcDocument document = LrcDocument.Create([], [new(TimeSpan.FromMilliseconds(1234), "a"), new(TimeSpan.FromMinutes(120), "b")]);

        Assert.Equal("[00:01.23]a\n[99:59.99]b", document.ToText());
    }

    [Fact]
    public void ParseRaw_WithAnEmptyOrBlankText_HasNoHeadersAndNoLines_AndNeverThrows()
    {
        Assert.Empty(LrcDocument.Parse("", false).LineList);
        Assert.Empty(LrcDocument.Parse("  \n ", false).HeaderList);
        Assert.Null(Record.Exception(() => LrcDocument.Parse("[００:０１.００]a", false)));
    }

    [Fact]
    public void AnOffsetThatIsNotANumber_IsKeptAsAHeader_AndAppliedAsNothing()
    {
        LrcDocument document = LrcDocument.Parse("[offset:abc]\n[00:01.00]x");

        Assert.Equal(("offset", "abc"), (document.HeaderList[0].Name, document.HeaderList[0].Value));
        Assert.Equal(TimeSpan.FromSeconds(1), document.LineList[0].Start);
    }
}
