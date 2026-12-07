using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class HandlerLyricsUploadTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly FakePublisher _publisher = new();
    private readonly FakeTimeProvider _time = new();
    private readonly LyricsTestStore _data;
    private readonly HandlerLyricsUpload _handler;

    public HandlerLyricsUploadTest()
    {
        _data = new(_store, UserID);
        NameKeyService serviceNameKey = new();
        _handler = new(new FakeUnitOfWorkFactory(_store), _publisher, serviceNameKey, new CreditSplittingService(serviceNameKey), _time);
    }

    private async Task<List<ResponseLyricsUpload>> Upload(params (string FileName, string Text)[] fileList)
    {
        return await _handler.Handle(new CommandLyricsUpload(UserID, [.. fileList.Select(x => new LyricsUploadFile(x.FileName, x.Text))]), TestContext.Current.CancellationToken);
    }

    private async Task<List<ResponseLyricsUpload>> UploadReplacing(params (string FileName, string Text)[] fileList)
    {
        return await _handler.Handle(new CommandLyricsUpload(UserID, [.. fileList.Select(x => new LyricsUploadFile(x.FileName, x.Text))], true), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Upload_WithReplace_OverwritesTextTitleArtistAlbumAndTheTimedFlag_AndKeepsTheID()
    {
        EntityLyrics existing = _data.AddLyrics("Song", "old words", "Album", "Artist");
        DateTime before = existing.TimeModified;
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        List<ResponseLyricsUpload> result = await UploadReplacing(("x.lrc", "[ti:SONG]\n[ar:Artist]\n[al:album]\n[00:01.00]new words"));

        ResponseLyricsUpload upload = Assert.Single(result);
        EntityLyrics stored = Assert.Single(_store.LyricsList);
        Assert.Equal(LyricsUploadOutcomeEnum.Replaced, upload.Outcome);
        Assert.Equal(existing.ID, upload.Lyrics!.ID);
        Assert.Equal(existing.ID, stored.ID);
        Assert.Equal(("SONG", "Artist", "album"), (stored.Title, stored.Artist, stored.Album));
        Assert.Contains("new words", stored.Text);
        Assert.True(stored.IsTimed);
        Assert.Equal(_time.Now.UtcDateTime, stored.TimeModified);
        Assert.NotEqual(before, stored.TimeModified);
        Assert.Equal(existing.MatchKey, stored.MatchKey);
    }

    [Fact]
    public async Task Upload_WithReplace_KeepsTheCouplings_DoesNotTouchTheSongs_AndCountsThem()
    {
        EntityLyrics existing = _data.AddLyrics("Song", "old", "Album", "Artist");
        EntityMediaFile song = _data.AddSong("Song", "Album", "Artist", lyricsID: existing.ID);
        DateTime songTime = song.TimeModified;

        List<ResponseLyricsUpload> result = await UploadReplacing(("x.lrc", "[ti:Song]\n[ar:Artist]\n[al:Album]\nnew"));

        Assert.Equal(existing.ID, song.LyricsID);
        Assert.Equal(songTime, song.TimeModified);
        Assert.Equal(1, Assert.Single(result).Lyrics!.SongCount);
    }

    [Fact]
    public async Task Upload_WithoutReplace_StillRefusesADuplicate_AndKeepsTheText()
    {
        _data.AddLyrics("Song", "old", "Album", "Artist");

        List<ResponseLyricsUpload> result = await Upload(("x.lrc", "[ti:Song]\n[ar:Artist]\n[al:Album]\nnew"));

        Assert.Equal(LyricsUploadOutcomeEnum.Duplicate, Assert.Single(result).Outcome);
        Assert.Equal("old", Assert.Single(_store.LyricsList).Text);
    }

    [Fact]
    public async Task Upload_WithReplace_TwoFilesWithOneKey_FirstReplacesSecondIsADuplicate()
    {
        _data.AddLyrics("Song", "old", null, "A");

        List<ResponseLyricsUpload> result = await UploadReplacing(("A - Song.lrc", "first"), ("a - SONG.lrc", "second"));

        Assert.Equal([LyricsUploadOutcomeEnum.Replaced, LyricsUploadOutcomeEnum.Duplicate], result.Select(x => x.Outcome));
        Assert.Equal("first", Assert.Single(_store.LyricsList).Text);
    }

    [Fact]
    public async Task Upload_WithReplace_ANewKey_IsCreatedAsBefore()
    {
        _data.AddLyrics("Other", "old");

        List<ResponseLyricsUpload> result = await UploadReplacing(("Song.lrc", "words"));

        Assert.Equal(LyricsUploadOutcomeEnum.Created, Assert.Single(result).Outcome);
        Assert.Equal(2, _store.LyricsList.Count);
    }

    [Fact]
    public async Task Upload_WithReplace_ABlankFile_IsStillEmpty_AndReplacesNothing()
    {
        _data.AddLyrics("Song", "old");

        List<ResponseLyricsUpload> result = await UploadReplacing(("Song.lrc", "  "));

        Assert.Equal(LyricsUploadOutcomeEnum.Empty, Assert.Single(result).Outcome);
        Assert.Equal("old", Assert.Single(_store.LyricsList).Text);
    }

    [Fact]
    public async Task Upload_WithReplace_NeverReachesAnotherUsersLyrics()
    {
        _data.AddLyrics("Song", "theirs", userID1: Guid.CreateVersion7());

        List<ResponseLyricsUpload> result = await UploadReplacing(("Song.lrc", "mine"));

        Assert.Equal(LyricsUploadOutcomeEnum.Created, Assert.Single(result).Outcome);
        Assert.Contains(_store.LyricsList, x => x.Text == "theirs");
    }

    [Fact]
    public async Task Upload_TitleArtistAndAlbumComeFromTheHeaders()
    {
        List<ResponseLyricsUpload> result = await Upload(("whatever.lrc", "[ti:Real Title]\n[ar:Real Artist]\n[al:Real Album]\n[00:01.00]x"));

        EntityLyrics lyrics = Assert.Single(_store.LyricsList);
        Assert.Equal(LyricsUploadOutcomeEnum.Created, Assert.Single(result).Outcome);
        Assert.Equal(("Real Title", "Real Artist", "Real Album"), (lyrics.Title, lyrics.Artist, lyrics.Album));
        Assert.True(lyrics.IsTimed);
        Assert.Equal(_data.Key("Real Title", "Real Album", "Real Artist"), lyrics.MatchKey);
    }

    [Fact]
    public async Task Upload_NoTitleHeader_ReadsTheFileNameAsArtistDashTitle()
    {
        await Upload(("Some Artist - Some Title.lrc", "words"));

        EntityLyrics lyrics = Assert.Single(_store.LyricsList);
        Assert.Equal("Some Title", lyrics.Title);
        Assert.Equal("Some Artist", lyrics.Artist);
    }

    [Fact]
    public async Task Upload_ArtistHeaderWinsOverTheFileNameArtist()
    {
        await Upload(("Name Artist - Title.lrc", "[ar:Header Artist]\nwords"));

        Assert.Equal("Header Artist", Assert.Single(_store.LyricsList).Artist);
    }

    [Fact]
    public async Task Upload_GibberishFileName_IsTheTitle()
    {
        await Upload(("x7#@!~2.lrc", "words"));

        Assert.Equal("x7#@!~2", Assert.Single(_store.LyricsList).Title);
    }

    [Fact]
    public async Task Upload_NothingToNameItBy_IsUntitledLyrics()
    {
        await Upload((".lrc", "words"));

        Assert.Equal("Untitled lyrics", Assert.Single(_store.LyricsList).Title);
    }

    [Fact]
    public async Task Upload_WhitespaceOnly_IsEmpty_AndStoresNothing()
    {
        List<ResponseLyricsUpload> result = await Upload(("a.lrc", "  \n\n "));

        Assert.Equal(LyricsUploadOutcomeEnum.Empty, Assert.Single(result).Outcome);
        Assert.Empty(_store.LyricsList);
    }

    [Fact]
    public async Task Upload_DuplicateKey_IsRefused_AndTheExistingTextIsUntouched()
    {
        EntityLyrics existing = _data.AddLyrics("Song", "mine", artist: "Artist");

        List<ResponseLyricsUpload> result = await Upload(("Artist - song.lrc", "other"));

        Assert.Equal(LyricsUploadOutcomeEnum.Duplicate, Assert.Single(result).Outcome);
        Assert.Equal("mine", Assert.Single(_store.LyricsList).Text);
        Assert.Equal(existing.ID, _store.LyricsList[0].ID);
    }

    [Fact]
    public async Task Upload_TwoFilesWithTheSameKeyInOneRequest_SecondIsADuplicate()
    {
        List<ResponseLyricsUpload> result = await Upload(("A - Song.lrc", "one"), ("a - SONG.lrc", "two"));

        Assert.Equal([LyricsUploadOutcomeEnum.Created, LyricsUploadOutcomeEnum.Duplicate], result.Select(x => x.Outcome));
        Assert.Equal("one", Assert.Single(_store.LyricsList).Text);
    }

    [Fact]
    public async Task Upload_CouplesWaitingSongs_BumpsThem_AndLeavesCoupledOnesAlone()
    {
        EntityLyrics other = _data.AddLyrics("Other");
        EntityMediaFile waiting = _data.AddSong("Song", "Album", "Artist");
        EntityMediaFile coupled = _data.AddSong("Song", "Album", "Artist", lyricsID: other.ID);
        EntityMediaFile different = _data.AddSong("Song", "Album", "Someone");
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        List<ResponseLyricsUpload> result = await Upload(("x.lrc", "[ti:Song]\n[ar:Artist]\n[al:Album]\nwords"));

        EntityLyrics created = _store.LyricsList.Single(x => x.Title == "Song");
        Assert.Equal(created.ID, waiting.LyricsID);
        Assert.Equal(_time.Now.UtcDateTime, waiting.TimeModified);
        Assert.Equal(other.ID, coupled.LyricsID);
        Assert.Null(different.LyricsID);
        Assert.Equal(1, Assert.Single(result).Lyrics!.SongCount);
    }

    [Theory]
    [InlineData("[ti:Song]\n[ar:Artist feat. Guest]\n[al:Album]\nwords", "x.lrc")]
    [InlineData("[ti:Song]\n[ar:Artist; Guest]\n[al:Album]\nwords", "x.lrc")]
    [InlineData("[al:Album]\nwords", "Artist feat. Guest - Song.lrc")]
    public async Task Upload_ACreditWithSeveralArtists_CouplesToTheSongOfItsFirstArtist(string text, string fileName)
    {
        EntityMediaFile song = _data.AddSong("Song", "Album", "Artist");

        await Upload((fileName, text));

        Assert.Equal(Assert.Single(_store.LyricsList).ID, song.LyricsID);
    }

    [Fact]
    public async Task Upload_SeveralFiles_LooksForTheirSongsInOneQuery_AndCountsEachOnesSongs()
    {
        _data.AddSong("One");
        _data.AddSong("Two");
        _data.AddSong("Two", "Other album");

        List<ResponseLyricsUpload> result = await Upload(("a.lrc", "[ti:One]\nx"), ("b.lrc", "[ti:Two]\nx"), ("c.lrc", "[ti:Nothing]\nx"));

        Assert.Equal(1, _store.LyricsCoupleCallCount);
        Assert.Equal([1, 1, 0], result.Select(x => x.Lyrics!.SongCount));
    }

    [Fact]
    public async Task Upload_OnlyRefusedFiles_DoNotLookForSongs()
    {
        await Upload(("a.lrc", "  "));

        Assert.Equal(0, _store.LyricsCoupleCallCount);
    }

    [Fact]
    public async Task Upload_NeverCouplesAnotherUsersSongs()
    {
        EntityMediaFile theirs = _data.AddSong("Song", userID1: Guid.CreateVersion7());

        await Upload(("x.lrc", "[ti:Song]\nwords"));

        Assert.Null(theirs.LyricsID);
    }

    [Fact]
    public async Task Upload_BomAndCrLf_Parse()
    {
        await Upload(("a.lrc", "﻿[ti:T]\r\n[00:01.00]a\r\n"));

        Assert.Equal("T", Assert.Single(_store.LyricsList).Title);
    }
}
