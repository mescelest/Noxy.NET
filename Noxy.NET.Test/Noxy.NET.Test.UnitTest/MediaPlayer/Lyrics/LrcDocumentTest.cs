using Noxy.NET.MediaPlayer.Application.Models.Lyrics;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class LrcDocumentTest
{
    [Fact]
    public void Parse_ReadsHeaders()
    {
        LrcDocument document = LrcDocument.Parse("[ti:Title]\n[ar:Artist]\n[al:Album]\n[00:01.00]hi");

        Assert.Equal("Title", document.Title);
        Assert.Equal("Artist", document.Artist);
        Assert.Equal("Album", document.Album);
        Assert.Single(document.LineList);
    }

    [Fact]
    public void Parse_LineWithTwoStamps_BecomesTwoLines()
    {
        LrcDocument document = LrcDocument.Parse("[00:10.00][00:02.50]chorus");

        Assert.Equal([TimeSpan.FromSeconds(2.5), TimeSpan.FromSeconds(10)], document.LineList.Select(x => x.Start!.Value));
        Assert.All(document.LineList, x => Assert.Equal("chorus", x.Text));
    }

    [Fact]
    public void Parse_Offset_MakesLinesComeEarlierByThatManyMilliseconds()
    {
        LrcDocument document = LrcDocument.Parse("[offset:500]\n[00:01.00]x");

        Assert.Equal(TimeSpan.FromSeconds(0.5), document.LineList[0].Start);
    }

    [Fact]
    public void Parse_NegativeResult_ClampsToZero()
    {
        LrcDocument document = LrcDocument.Parse("[offset:5000]\n[00:01.00]x");

        Assert.Equal(TimeSpan.Zero, document.LineList[0].Start);
    }

    [Fact]
    public void Parse_NegativeOffset_MakesLinesComeLater()
    {
        LrcDocument document = LrcDocument.Parse("[offset:-1000]\n[00:01.00]x");

        Assert.Equal(TimeSpan.FromSeconds(2), document.LineList[0].Start);
    }

    [Fact]
    public void Parse_WordStamps_AreDropped()
    {
        LrcDocument document = LrcDocument.Parse("[00:01.00]<00:01.10>a <00:01.50>b");

        Assert.Equal("a b", Assert.Single(document.LineList).Text);
    }

    [Fact]
    public void Parse_LinesAreSortedByStart_StableForEqualTimes()
    {
        LrcDocument document = LrcDocument.Parse("[00:05.00]late\n[00:01.00]first\n[00:01.00]second");

        Assert.Equal(["first", "second", "late"], document.LineList.Select(x => x.Text));
    }

    [Fact]
    public void Parse_PlainText_IsNotTimedAndKeepsLines()
    {
        LrcDocument document = LrcDocument.Parse("one\n\ntwo");

        Assert.False(document.IsTimed);
        Assert.Equal(["one", "", "two"], document.LineList.Select(x => x.Text));
        Assert.All(document.LineList, x => Assert.Null(x.Start));
    }

    [Fact]
    public void Parse_UnstampedLineInTimedFile_KeepsTheTextWithNullStart()
    {
        LrcDocument document = LrcDocument.Parse("[00:01.00]a\nnote\n[00:02.00]b");

        Assert.True(document.IsTimed);
        Assert.Equal(["a", "note", "b"], document.LineList.Select(x => x.Text));
        Assert.Null(document.LineList[1].Start);
    }

    [Fact]
    public void Parse_BomAndCrLf_Parse()
    {
        LrcDocument document = LrcDocument.Parse("﻿[ti:T]\r\n[00:01.00]a\r\n[00:02.00]b\r\n");

        Assert.Equal("T", document.Title);
        Assert.Equal(["a", "b"], document.LineList.Select(x => x.Text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n  ")]
    [InlineData("[[[[]]]]")]
    [InlineData("[00:xx.00]a")]
    [InlineData("[offset:abc]\n[00:01.00]a")]
    [InlineData("[99999999999:99.99]a")]
    [InlineData("[００:０１.００]a")]
    [InlineData("[٠٠:٠١]a <００:０１>b")]
    public void Parse_Rubbish_NeverThrows(string text)
    {
        Exception? exception = Record.Exception(() => LrcDocument.Parse(text));

        Assert.Null(exception);
    }

    [Fact]
    public void Parse_HugeMinutes_Parses()
    {
        LrcDocument document = LrcDocument.Parse("[99:59.99]end");

        Assert.Equal(TimeSpan.FromSeconds(99 * 60 + 59.99), document.LineList[0].Start);
    }

    [Theory]
    [InlineData("[00:01]a", 1.0)]
    [InlineData("[00:01.5]a", 1.5)]
    [InlineData("[00:01.50]a", 1.5)]
    [InlineData("[00:01.500]a", 1.5)]
    [InlineData("[00:01:50]a", 1.5)]
    public void Parse_AcceptsTheCommonFractionForms(string text, double seconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(seconds), LrcDocument.Parse(text).LineList[0].Start);
    }
}
