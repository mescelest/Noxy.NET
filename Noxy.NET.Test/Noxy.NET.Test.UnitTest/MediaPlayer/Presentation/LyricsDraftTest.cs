using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsDraftTest
{
    private const string Sample = "[ve:1]\n[ti:Title]\n[ar:Artist]\n[al:Album]\n[offset:300]\n[00:01.50]one\n[00:03.00]two\nnote\n[01:02.03]three";

    private static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void FromText_ReadsTheFieldsAndTheLinesAsWritten()
    {
        LyricsDraft draft = LyricsDraft.FromText(Sample);

        Assert.Equal(("Title", "Artist", "Album"), (draft.Title, draft.Artist, draft.Album));
        Assert.Equal(300, draft.OffsetMilliseconds);
        Assert.Equal(["one", "two", "note", "three"], draft.LineList.Select(x => x.Text));
        Assert.Equal([Seconds(1.5), Seconds(3), null, Seconds(62.03)], draft.LineList.Select(x => x.Time));
        Assert.All(draft.LineList, x => Assert.NotEqual(Guid.Empty, x.Key));
        Assert.Equal(4, draft.LineList.Select(x => x.Key).Distinct().Count());
    }

    [Fact]
    public void FromText_ThenToText_KeepsTheOffsetAsAHeaderAndTheStampsAsWritten()
    {
        LyricsDraft draft = LyricsDraft.FromText(Sample);

        LrcDocument written = LrcDocument.Parse(draft.ToText(), false);

        Assert.Contains(new LrcHeader("offset", "300"), written.HeaderList);
        Assert.Equal([Seconds(1.5), Seconds(3), null, Seconds(62.03)], written.LineList.Select(x => x.Start));
    }

    [Fact]
    public void FromText_ToText_IsStable()
    {
        LyricsDraft first = LyricsDraft.FromText(Sample);
        string once = first.ToText();

        Assert.Equal(once, LyricsDraft.FromText(once).ToText());
    }

    [Fact]
    public void TheHeadersNotShown_AreKeptAndWrittenBack()
    {
        LyricsDraft draft = LyricsDraft.FromText("[re:Editor]\n[ve:2]\n[zz:other]\n[ti:T]\n[00:01.00]x");

        LrcDocument written = LrcDocument.Parse(draft.ToText(), false);

        Assert.Contains(new LrcHeader("re", "Editor"), written.HeaderList);
        Assert.Contains(new LrcHeader("ve", "2"), written.HeaderList);
        Assert.Contains(new LrcHeader("zz", "other"), written.HeaderList);
        Assert.Contains(new LrcHeader("ti", "T"), written.HeaderList);
    }

    [Fact]
    public void SettingAFieldToEmpty_RemovesItsHeader()
    {
        LyricsDraft draft = LyricsDraft.FromText(Sample);

        draft.Title = "  ";
        draft.OffsetMilliseconds = null;

        Assert.Null(draft.Title);
        Assert.Null(draft.OffsetMilliseconds);
        LrcDocument written = LrcDocument.Parse(draft.ToText(), false);
        Assert.DoesNotContain(written.HeaderList, x => x.Name is "ti" or "offset");
    }

    [Fact]
    public void SettingAFieldThatWasNotThere_AddsItsHeader()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]x");

        draft.Title = "New";
        draft.Author = "Me";
        draft.MadeBy = "Tool";
        draft.Length = "03:45";
        draft.OffsetMilliseconds = -250;

        LrcDocument written = LrcDocument.Parse(draft.ToText(), false);
        Assert.Equal([("ti", "New"), ("au", "Me"), ("by", "Tool"), ("length", "03:45"), ("offset", "-250")], written.HeaderList.Select(x => (x.Name, x.Value)));
    }

    [Fact]
    public void AnOffsetThatIsNotANumber_ReadsAsNone_AndIsReplacedWhenSet()
    {
        LyricsDraft draft = LyricsDraft.FromText("[offset:abc]\n[00:01.00]x");

        Assert.Null(draft.OffsetMilliseconds);

        draft.OffsetMilliseconds = 100;
        Assert.Equal(100, draft.OffsetMilliseconds);
        Assert.Single(LrcDocument.Parse(draft.ToText(), false).HeaderList, x => x.Name == "offset");
    }

    [Fact]
    public void TheOffset_NeverChangesTheLines()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:10.00]x");

        draft.OffsetMilliseconds = 5000;

        Assert.Equal(Seconds(10), Assert.Single(draft.LineList).Time);
        Assert.Equal(Seconds(10), Assert.Single(LrcDocument.Parse(draft.ToText(), false).LineList).Start);
    }

    [Fact]
    public void Add_AppendsAnEmptyUntimedLine_OrInsertsAtAnIndex()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]a\n[00:02.00]b");

        LyricsDraftLine last = draft.Add("end");
        LyricsDraftLine middle = draft.Add("mid", 1);

        Assert.Equal(["a", "mid", "b", "end"], draft.LineList.Select(x => x.Text));
        Assert.Null(last.Time);
        Assert.Null(middle.Time);
    }

    [Fact]
    public void Add_AnIndexOutsideTheList_IsClamped()
    {
        LyricsDraft draft = LyricsDraft.FromText("a");

        draft.Add("far", 99);
        draft.Add("first", -5);

        Assert.Equal(["first", "a", "far"], draft.LineList.Select(x => x.Text));
    }

    [Fact]
    public void Remove_DeletesTheLine_AndAnUnknownKeyChangesNothing()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]a\n[00:02.00]b");
        Guid first = draft.LineList[0].Key;

        draft.Remove(first);
        draft.Remove(Guid.CreateVersion7());

        Assert.Equal(["b"], draft.LineList.Select(x => x.Text));
    }

    [Fact]
    public void Move_ReordersWithoutChangingTheTimes()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]a\n[00:02.00]b\n[00:03.00]c");

        draft.Move(draft.LineList[0].Key, 2);

        Assert.Equal(["b", "c", "a"], draft.LineList.Select(x => x.Text));
        Assert.Equal([Seconds(2), Seconds(3), Seconds(1)], draft.LineList.Select(x => x.Time));
    }

    [Fact]
    public void Move_ToAnIndexOutsideTheList_GoesToTheEnd_OrTheStart()
    {
        LyricsDraft draft = LyricsDraft.FromText("a\nb\nc");

        draft.Move(draft.LineList[0].Key, 50);
        Assert.Equal(["b", "c", "a"], draft.LineList.Select(x => x.Text));

        draft.Move(draft.LineList[2].Key, -3);
        Assert.Equal(["a", "b", "c"], draft.LineList.Select(x => x.Text));
    }

    [Fact]
    public void SetText_ChangesOneLine()
    {
        LyricsDraft draft = LyricsDraft.FromText("a\nb");

        draft.SetText(draft.LineList[1].Key, "changed");

        Assert.Equal(["a", "changed"], draft.LineList.Select(x => x.Text));
    }

    [Fact]
    public void SetTime_RoundsToHundredths_AndNoneMakesTheLinePlain()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]a");
        Guid key = draft.LineList[0].Key;

        draft.SetTime(key, TimeSpan.FromMilliseconds(2345));
        Assert.Equal(TimeSpan.FromMilliseconds(2350), draft.LineList[0].Time);

        draft.SetTime(key, null);
        Assert.Null(draft.LineList[0].Time);
    }

    [Fact]
    public void Step_MovesTheTime_FromNoneItStartsAtZero_AndStaysInRange()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]a\nb");
        Guid timed = draft.LineList[0].Key;
        Guid untimed = draft.LineList[1].Key;

        draft.Step(timed, Seconds(1));
        draft.Step(untimed, Seconds(1));
        Assert.Equal([Seconds(2), Seconds(1)], draft.LineList.Select(x => x.Time));

        draft.Step(timed, Seconds(-100));
        Assert.Equal(TimeSpan.Zero, draft.LineList[0].Time);
    }

    [Fact]
    public void Stamp_SetsTheTimeFromThePosition_Rounded()
    {
        LyricsDraft draft = LyricsDraft.FromText("a");

        draft.Stamp(draft.LineList[0].Key, TimeSpan.FromMilliseconds(61234));

        Assert.Equal(TimeSpan.FromMilliseconds(61230), draft.LineList[0].Time);
    }

    [Fact]
    public void Paste_MakesALinePerRow_SkipsBlankRows_AndReturnsTheNewLines()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]first");

        List<LyricsDraftLine> added = draft.Paste("one\n\n  \ntwo\r\nthree");

        Assert.Equal(["one", "two", "three"], added.Select(x => x.Text));
        Assert.Equal(["first", "one", "two", "three"], draft.LineList.Select(x => x.Text));
        Assert.All(added, x => Assert.Null(x.Time));
    }

    [Fact]
    public void Paste_ARowThatStartsWithStamps_KeepsThem_OneLinePerStamp()
    {
        LyricsDraft draft = LyricsDraft.FromText("");

        List<LyricsDraftLine> added = draft.Paste("[00:10.00][00:02.50]chorus\n[00:20.00]verse");

        Assert.Equal(["chorus", "chorus", "verse"], added.Select(x => x.Text));
        Assert.Equal([Seconds(10), Seconds(2.5), Seconds(20)], added.Select(x => x.Time));
    }

    [Fact]
    public void Paste_AtAnIndex_InsertsThere()
    {
        LyricsDraft draft = LyricsDraft.FromText("a\nb");

        draft.Paste("x\ny", 1);

        Assert.Equal(["a", "x", "y", "b"], draft.LineList.Select(x => x.Text));
    }

    [Fact]
    public void Paste_ARowThatIsOnlyAHeader_IsSkipped()
    {
        LyricsDraft draft = LyricsDraft.FromText("");

        List<LyricsDraftLine> added = draft.Paste("[ti:Pasted]\nwords");

        Assert.Equal(["words"], added.Select(x => x.Text));
        Assert.Null(draft.Title);
    }

    [Fact]
    public void Shift_MovesOnlyTheTimedLinesOfTheKeys_AndClampsAtZero()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]a\n[00:10.00]b\nplain\n[00:20.00]d");
        List<Guid> keyList = [draft.LineList[0].Key, draft.LineList[1].Key, draft.LineList[2].Key];

        draft.Shift(keyList, Seconds(-2));

        Assert.Equal([TimeSpan.Zero, Seconds(8), null, Seconds(20)], draft.LineList.Select(x => x.Time));

        draft.Shift(keyList, Seconds(2.5));
        Assert.Equal([Seconds(2.5), Seconds(10.5), null, Seconds(20)], draft.LineList.Select(x => x.Time));
    }

    [Fact]
    public void Shift_NeverChangesTheOffsetHeader()
    {
        LyricsDraft draft = LyricsDraft.FromText("[offset:300]\n[00:05.00]a");

        draft.Shift([draft.LineList[0].Key], Seconds(1));

        Assert.Equal(300, draft.OffsetMilliseconds);
    }

    [Fact]
    public void ClearTime_MakesTheLinesOfTheKeysPlain()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]a\n[00:10.00]b");

        draft.ClearTime([draft.LineList[1].Key]);

        Assert.Equal([Seconds(1), null], draft.LineList.Select(x => x.Time));
    }

    [Fact]
    public void IndexOf_IsTheIndexOfTheLine_AndMinusOneForAnUnknownKey()
    {
        LyricsDraft draft = LyricsDraft.FromText("a\nb");

        Assert.Equal(1, draft.IndexOf(draft.LineList[1].Key));
        Assert.Equal(-1, draft.IndexOf(Guid.NewGuid()));
    }

    [Fact]
    public void ToText_WritesTheLinesInTheOrderOnScreen_NotSortedByTime()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:09.00]late\n[00:01.00]early");

        draft.Move(draft.LineList[0].Key, 1);

        Assert.Equal("[00:01.00]early\n[00:09.00]late", draft.ToText());
    }

    [Fact]
    public void IsDirty_FollowsEdits_AndIsFalseAgainWhenTheyAreUndoneByHand()
    {
        LyricsDraft draft = LyricsDraft.FromText(Sample);
        Assert.False(draft.IsDirty);

        draft.SetText(draft.LineList[0].Key, "changed");
        Assert.True(draft.IsDirty);

        draft.SetText(draft.LineList[0].Key, "one");
        Assert.False(draft.IsDirty);
    }

    [Fact]
    public void MarkSaved_MakesTheCurrentStateTheCleanOne()
    {
        LyricsDraft draft = LyricsDraft.FromText("a");
        draft.Add("b");
        Assert.True(draft.IsDirty);

        draft.MarkSaved();

        Assert.False(draft.IsDirty);
    }

    [Fact]
    public void ADraftOfNothing_HasNoLinesAndWritesNothing()
    {
        LyricsDraft draft = LyricsDraft.FromText("");

        Assert.Empty(draft.LineList);
        Assert.Equal(string.Empty, draft.ToText());
    }

    [Fact]
    public void ADraftWithNoTimedLine_IsWrittenAsPlainText_WithItsHeaders()
    {
        LyricsDraft draft = LyricsDraft.FromText("[ti:Words]\none\ntwo");

        Assert.Equal("[ti:Words]\none\ntwo", draft.ToText());
    }

    [Fact]
    public void TheKeysOfTheLines_AreStableAcrossEdits()
    {
        LyricsDraft draft = LyricsDraft.FromText("a\nb");
        Guid key = draft.LineList[1].Key;

        draft.Move(draft.LineList[0].Key, 1);
        draft.SetText(key, "changed");

        Assert.Equal(key, draft.LineList[0].Key);
    }

    [Fact]
    public void CurrentKeyAt_IsTheLastTimedLineThatHasStarted_AndNoneBeforeTheFirst()
    {
        LyricsDraft draft = LyricsDraft.FromText(Sample);

        Assert.Null(draft.CurrentKeyAt(Seconds(1)));
        Assert.Equal(draft.LineList[0].Key, draft.CurrentKeyAt(Seconds(1.5)));
        Assert.Equal(draft.LineList[1].Key, draft.CurrentKeyAt(Seconds(30)));
        Assert.Equal(draft.LineList[3].Key, draft.CurrentKeyAt(Seconds(100)));
    }

    [Theory]
    [InlineData(17240, 0, 17000)]
    [InlineData(17990, 0, 17000)]
    [InlineData(17240, 1, 17200)]
    [InlineData(17990, 1, 17900)]
    [InlineData(17240, 2, 17240)]
    public void Stamp_KeepsOnlyTheDecimalsAsked_CutOffNotRoundedUp(int positionMilliseconds, int decimals, int expectedMilliseconds)
    {
        LyricsDraft draft = LyricsDraft.FromText("a");

        draft.Stamp(draft.LineList[0].Key, TimeSpan.FromMilliseconds(positionMilliseconds), decimals);

        Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), draft.LineList[0].Time);
    }

    private static ResponseLyricsLookup Candidate(string text) => new() { Title = "Africa", Artist = "Toto", Album = "Toto IV", DurationSeconds = 295, IsTimed = text.StartsWith('['), Text = text };

    [Fact]
    public void ImportLookup_ReplacesTheLines_AndMarksTheDraftDirty()
    {
        LyricsDraft draft = LyricsDraft.FromText("[00:01.00]old one\n[00:02.00]old two");
        draft.MarkSaved();
        Guid oldKey = draft.LineList[0].Key;

        draft.ImportLookup(Candidate("[00:05.50]new one\n[00:07.00]new two\n[00:09.00]new three"));

        Assert.Equal(["new one", "new two", "new three"], draft.LineList.Select(x => x.Text));
        Assert.Equal([TimeSpan.FromSeconds(5.5), TimeSpan.FromSeconds(7), TimeSpan.FromSeconds(9)], draft.LineList.Select(x => x.Time));
        Assert.DoesNotContain(draft.LineList, x => x.Key == oldKey);
        Assert.True(draft.IsDirty);
    }

    [Fact]
    public void ImportLookup_FillsOnlyBlankFields()
    {
        LyricsDraft draft = LyricsDraft.FromText("[ti:My title]\n[00:01.00]x");

        draft.ImportLookup(Candidate("[00:01.00]y"));

        Assert.Equal(("My title", "Toto", "Toto IV"), (draft.Title, draft.Artist, draft.Album));
    }

    [Fact]
    public void ImportLookup_OfPlainText_GivesUntimedLines()
    {
        LyricsDraft draft = LyricsDraft.FromText(string.Empty);

        draft.ImportLookup(Candidate("first\nsecond"));

        Assert.Equal(["first", "second"], draft.LineList.Select(x => x.Text));
        Assert.All(draft.LineList, x => Assert.Null(x.Time));
    }

    [Fact]
    public void ImportLookup_TakesTheOffsetOfTheImportedText_AndDropsTheOldOne()
    {
        LyricsDraft draft = LyricsDraft.FromText("[offset:300]\n[00:01.00]old");

        draft.ImportLookup(Candidate("[offset:-200]\n[00:01.00]new"));
        Assert.Equal(-200, draft.OffsetMilliseconds);

        draft.ImportLookup(Candidate("[00:01.00]newer"));
        Assert.Null(draft.OffsetMilliseconds);
    }
}
