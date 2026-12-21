using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class LyricsFlowTest
{
    private static byte[] Text(string text) => Encoding.UTF8.GetBytes(text);

    private static async Task<List<ResponseLyricsUpload>> Upload(MediaApiClient api, ApiAccount user, params (string FileName, string Text)[] fileList)
    {
        HttpResponseMessage response = await api.UploadLyrics(user.Token, [.. fileList.Select(x => (x.FileName, Text(x.Text)))]);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJson<List<ResponseLyricsUpload>>();
    }

    private static async Task<List<ResponseLyrics>> List(MediaApiClient api, ApiAccount user)
    {
        HttpResponseMessage response = await api.GetLyricsList(user.Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJson<List<ResponseLyrics>>();
    }

    private static string DeleteBody(params Guid[] idList) => JsonSerializer.Serialize(new { idList });

    private static async Task<ResponseMediaFile> UploadSongWithTagLyrics(MediaApiClient api, ApiAccount user, string lyrics)
    {
        byte[] file = MediaFileFixture.CreateTaggedMp3(tag =>
        {
            tag.Title = "Song";
            tag.Performers = ["Artist"];
            tag.Album = "Album";
            tag.Lyrics = lyrics;
        });
        HttpResponseMessage response = await api.Upload(user.Token, file, "song.mp3", "Song");
        response.EnsureSuccessStatusCode();

        return (await api.WaitForMediaFileList(user.Token, 1)).Single();
    }

    [Fact]
    public async Task Create_CouplesTheSong_ListsTheLyrics_AndASecondCreateIsAConflictUnlessItReplaces()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid songID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        string body = $$"""{"title":"Africa","artist":"Toto","text":"[00:01.00]I hear the drums","mediaFileID":"{{songID}}"}""";

        HttpResponseMessage created = await api.SendJson(user.Token, HttpMethod.Post, "/Lyrics/Create", body);
        HttpResponseMessage repeated = await api.SendJson(user.Token, HttpMethod.Post, "/Lyrics/Create", body);
        HttpResponseMessage replaced = await api.SendJson(user.Token, HttpMethod.Post, "/Lyrics/Create", body.Replace("}", ",\"replace\":true}"));

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        ResponseLyrics listed = Assert.Single(await List(api, user));
        Assert.Equal(("Africa", "Toto", true, 1), (listed.Title, listed.Artist, listed.IsTimed, listed.SongCount));
        Assert.Equal((await created.ReadJson<ResponseLyrics>()).ID, listed.ID);
    }

    [Fact]
    public async Task Upload_ThenList_ShowsTheLyrics()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        List<ResponseLyricsUpload> result = await Upload(api, user, ("Artist - Song.lrc", "[00:01.00]one"));
        ResponseLyrics listed = Assert.Single(await List(api, user));

        Assert.Equal(LyricsUploadOutcomeEnum.Created, Assert.Single(result).Outcome);
        Assert.Equal(("Song", "Artist", true, 0), (listed.Title, listed.Artist, listed.IsTimed, listed.SongCount));
    }

    [Fact]
    public async Task Upload_TheSameKeyTwice_SecondIsADuplicate()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        await Upload(api, user, ("Artist - Song.lrc", "one"));
        List<ResponseLyricsUpload> second = await Upload(api, user, ("artist - SONG.lrc", "two"));

        Assert.Equal(LyricsUploadOutcomeEnum.Duplicate, Assert.Single(second).Outcome);
        Assert.Single(await List(api, user));
    }

    [Fact]
    public async Task Upload_AWindows1252File_KeepsItsAccentedLetters()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        byte[] file = [.. "[ti:Caf"u8, 0xE9, .. "]\n[ar:M"u8, 0xFC, .. "ller]\n[00:01.00]na"u8, 0xEF, .. "ve"u8];

        HttpResponseMessage response = await api.UploadLyrics(user.Token, ("old.lrc", file));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        ResponseLyrics lyrics = Assert.Single(await List(api, user));
        Assert.Equal(("Café", "Müller"), (lyrics.Title, lyrics.Artist));
        ResponseLyricsDetail detail = await (await api.GetLyrics(user.Token, lyrics.ID)).ReadJson<ResponseLyricsDetail>();
        Assert.Equal("naïve", Assert.Single(detail.LineList).Text);
    }

    [Fact]
    public async Task Upload_WithReplace_OverwritesTheLyrics_KeepsTheID_AndTheSongCoupled()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseMediaFile song = await UploadSongWithTagLyrics(api, user, "old words");
        ResponseLyrics before = Assert.Single(await List(api, user));

        HttpResponseMessage response = await api.UploadLyricsReplacing(user.Token, ("x.lrc", Text("[ti:Song]\n[ar:Artist]\n[al:Album]\n[00:01.00]new words")));
        List<ResponseLyricsUpload> result = await response.ReadJson<List<ResponseLyricsUpload>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(LyricsUploadOutcomeEnum.Replaced, Assert.Single(result).Outcome);
        ResponseLyrics after = Assert.Single(await List(api, user));
        Assert.Equal((before.ID, true, 1), (after.ID, after.IsTimed, after.SongCount));
        ResponseLyricsDetail detail = await (await api.GetLyrics(user.Token, after.ID)).ReadJson<ResponseLyricsDetail>();
        Assert.Equal("new words", Assert.Single(detail.LineList).Text);
        Assert.Equal(song.TimeModified, Assert.Single(await api.GetMediaFileList(user.Token)).TimeModified);
    }

    [Fact]
    public async Task Upload_WithoutReplace_TheSameFile_IsStillADuplicate()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await Upload(api, user, ("Artist - Song.lrc", "one"));

        List<ResponseLyricsUpload> second = await Upload(api, user, ("Artist - Song.lrc", "two"));

        Assert.Equal(LyricsUploadOutcomeEnum.Duplicate, Assert.Single(second).Outcome);
    }

    private static string LinkBody(params Guid[] mediaFileIDList) => JsonSerializer.Serialize(new { mediaFileIDList });

    [Fact]
    public async Task LinkSongs_CouplesExactlyTheList_AndMovesTheModifiedTime()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseLyrics lyrics = (await Upload(api, user, ("Song.lrc", "words"))).Single().Lyrics!;
        ResponseMediaFile first = await api.UploadAndWait(user, "First");
        ResponseMediaFile second = await api.UploadAndWait(user, "Second");

        HttpResponseMessage response = await api.LinkLyricsSongs(user.Token, lyrics.ID, LinkBody(first.ID));
        ResponseLyrics answer = await response.ReadJson<ResponseLyrics>();
        List<ResponseMediaFile> afterFirst = await api.GetMediaFileList(user.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, answer.SongCount);
        Assert.Equal(lyrics.ID, afterFirst.Single(x => x.ID == first.ID).LyricsID);
        Assert.Null(afterFirst.Single(x => x.ID == second.ID).LyricsID);
        Assert.True(afterFirst.Single(x => x.ID == first.ID).TimeModified > first.TimeModified);

        await api.LinkLyricsSongs(user.Token, lyrics.ID, LinkBody(second.ID));
        List<ResponseMediaFile> afterSecond = await api.GetMediaFileList(user.Token);

        Assert.Null(afterSecond.Single(x => x.ID == first.ID).LyricsID);
        Assert.Equal(lyrics.ID, afterSecond.Single(x => x.ID == second.ID).LyricsID);
    }

    [Fact]
    public async Task LinkSongs_AboveTheConfiguredLimit_IsABadRequestThatNamesTheLimit()
    {
        await using ApiFactory factory = new(new() { [ConfigurationPath.Combine("Lyrics", "MaxLinkedSongs")] = "1" });
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseLyrics lyrics = (await Upload(api, user, ("Song.lrc", "words"))).Single().Lyrics!;
        ResponseMediaFile first = await api.UploadAndWait(user, "First");
        ResponseMediaFile second = await api.UploadAndWait(user, "Second");

        HttpResponseMessage response = await api.LinkLyricsSongs(user.Token, lyrics.ID, LinkBody(first.ID, second.ID));
        ResponseLyricsLimits limits = await (await api.GetLyricsLimits(user.Token)).ReadJson<ResponseLyricsLimits>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("1", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, limits.MaxLinkedSongs);
        Assert.All(await api.GetMediaFileList(user.Token), x => Assert.Null(x.LyricsID));
    }

    [Fact]
    public async Task LinkSongs_TheDefaultLimitIsTen()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        ResponseLyricsLimits limits = await (await api.GetLyricsLimits(user.Token)).ReadJson<ResponseLyricsLimits>();

        Assert.Equal(100, limits.MaxLinkedSongs);
    }

    [Fact]
    public async Task LinkSongs_AnotherUsersLyricsOrSong_IsNotFound()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount owner = await api.SignUp("a@example.com");
        ApiAccount other = await api.SignUp("b@example.com");
        ResponseLyrics lyrics = (await Upload(api, owner, ("Song.lrc", "words"))).Single().Lyrics!;
        ResponseMediaFile theirSong = await api.UploadAndWait(other, "Theirs");
        ResponseMediaFile mySong = await api.UploadAndWait(owner, "Mine");

        Assert.Equal(HttpStatusCode.NotFound, (await api.LinkLyricsSongs(other.Token, lyrics.ID, LinkBody(theirSong.ID))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.LinkLyricsSongs(owner.Token, lyrics.ID, LinkBody(theirSong.ID))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.LinkLyricsSongs(null, lyrics.ID, LinkBody(mySong.ID))).StatusCode);
        Assert.Null(Assert.Single(await api.GetMediaFileList(owner.Token)).LyricsID);
    }

    private static string UpdateBody(string title, string? artist = null, string? album = null, string text = "[00:01.00]words", bool replaceExisting = false)
    {
        return JsonSerializer.Serialize(new { title, artist, album, text, replaceExisting });
    }

    [Fact]
    public async Task Source_ReturnsTheStoredTextAndFields_ForTheOwnerOnly()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount owner = await api.SignUp("a@example.com");
        ApiAccount other = await api.SignUp("b@example.com");
        ResponseLyrics lyrics = (await Upload(api, owner, ("Artist - Song.lrc", "[ti:Song]\n[al:Album]\n[offset:300]\n[00:01.00]one"))).Single().Lyrics!;

        HttpResponseMessage response = await api.GetLyricsSource(owner.Token, lyrics.ID);
        ResponseLyricsSource source = await response.ReadJson<ResponseLyricsSource>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(("Song", "Artist", "Album", true), (source.Title, source.Artist, source.Album, source.IsTimed));
        Assert.Contains("[offset:300]", source.Text);
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetLyricsSource(other.Token, lyrics.ID)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetLyricsSource(null, lyrics.ID)).StatusCode);
    }

    [Fact]
    public async Task Update_SavesTheTextAndFields_AndTheListAndSourceShowThem()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseLyrics lyrics = (await Upload(api, user, ("Song.lrc", "words"))).Single().Lyrics!;

        HttpResponseMessage response = await api.UpdateLyrics(user.Token, lyrics.ID, UpdateBody("Renamed", "Someone", "An album", "[00:05.00]new\n[00:06.00]lines"));
        ResponseLyrics answer = await response.ReadJson<ResponseLyrics>();
        ResponseLyricsSource source = await (await api.GetLyricsSource(user.Token, lyrics.ID)).ReadJson<ResponseLyricsSource>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal((lyrics.ID, "Renamed", true), (answer.ID, answer.Title, answer.IsTimed));
        ResponseLyrics listed = Assert.Single(await List(api, user));
        Assert.Equal(("Renamed", "Someone", "An album"), (listed.Title, listed.Artist, listed.Album));
        Assert.Equal("[00:05.00]new\n[00:06.00]lines", source.Text);
    }

    [Fact]
    public async Task Update_ATakenKey_Is409WithoutTheFlag_AndWithItTheOtherLyricsAreReplacedAndTheirSongsMoved()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseMediaFile song = await UploadSongWithTagLyrics(api, user, "taken words");
        ResponseLyrics taken = Assert.Single(await List(api, user));
        ResponseLyrics mine = (await Upload(api, user, ("Other.lrc", "mine"))).Single().Lyrics!;

        HttpResponseMessage refused = await api.UpdateLyrics(user.Token, mine.ID, UpdateBody("Song", "Artist", "Album", "mine edited"));
        HttpResponseMessage accepted = await api.UpdateLyrics(user.Token, mine.ID, UpdateBody("Song", "Artist", "Album", "mine edited", true));

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        List<ResponseLyrics> after = await List(api, user);
        ResponseLyrics only = Assert.Single(after);
        Assert.Equal(mine.ID, only.ID);
        Assert.NotEqual(taken.ID, only.ID);
        Assert.Equal(1, only.SongCount);
        ResponseMediaFile movedSong = Assert.Single(await api.GetMediaFileList(user.Token));
        Assert.Equal(mine.ID, movedSong.LyricsID);
        Assert.True(movedSong.TimeModified > song.TimeModified);
    }

    [Fact]
    public async Task Update_AnotherUsersLyrics_BlankTitle_TooLongText_AndNoLogin_AreRefused()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount owner = await api.SignUp("a@example.com");
        ApiAccount other = await api.SignUp("b@example.com");
        ResponseLyrics lyrics = (await Upload(api, owner, ("Song.lrc", "words"))).Single().Lyrics!;

        Assert.Equal(HttpStatusCode.NotFound, (await api.UpdateLyrics(other.Token, lyrics.ID, UpdateBody("Hacked"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.UpdateLyrics(owner.Token, lyrics.ID, UpdateBody("  "))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.UpdateLyrics(owner.Token, lyrics.ID, UpdateBody("Song", text: new string('x', 512 * 1024 + 1)))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.UpdateLyrics(null, lyrics.ID, UpdateBody("Song"))).StatusCode);
        Assert.Equal("Song", Assert.Single(await List(api, owner)).Title);
    }

    [Fact]
    public async Task Upload_AnEmptyFile_IsReportedEmpty()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        List<ResponseLyricsUpload> result = await Upload(api, user, ("a.lrc", "  "));

        Assert.Equal(LyricsUploadOutcomeEnum.Empty, Assert.Single(result).Outcome);
        Assert.Empty(await List(api, user));
    }

    [Fact]
    public async Task Detail_OfTimedLyrics_HasStartSeconds()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseLyrics lyrics = (await Upload(api, user, ("Song.lrc", "[00:01.50]one\n[00:03.00]two"))).Single().Lyrics!;

        HttpResponseMessage response = await api.GetLyrics(user.Token, lyrics.ID);
        ResponseLyricsDetail detail = await response.ReadJson<ResponseLyricsDetail>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([1.5, 3.0], detail.LineList.Select(x => x.StartSeconds!.Value));
    }

    [Fact]
    public async Task AnotherUsersLyrics_AreNotFound_ForDetailAndDelete_AndStay()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount owner = await api.SignUp("a@example.com");
        ApiAccount other = await api.SignUp("b@example.com");
        ResponseLyrics lyrics = (await Upload(api, owner, ("Song.lrc", "words"))).Single().Lyrics!;

        Assert.Equal(HttpStatusCode.NotFound, (await api.GetLyrics(other.Token, lyrics.ID)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.DeleteLyrics(other.Token, DeleteBody(lyrics.ID))).StatusCode);
        Assert.Empty(await List(api, other));
        Assert.Single(await List(api, owner));
    }

    [Fact]
    public async Task SongUploadWithTagLyrics_CouplesTheSong_AndDeletingTheLyricsUncouplesIt()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        ResponseMediaFile song = await UploadSongWithTagLyrics(api, user, "la la");
        ResponseLyrics lyrics = Assert.Single(await List(api, user));
        Assert.Equal(lyrics.ID, song.LyricsID);
        Assert.Equal(1, lyrics.SongCount);

        HttpResponseMessage delete = await api.DeleteLyrics(user.Token, DeleteBody(lyrics.ID));

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        ResponseMediaFile after = Assert.Single(await api.GetMediaFileList(user.Token));
        Assert.Null(after.LyricsID);
        Assert.True(after.TimeModified > song.TimeModified);
        Assert.Empty(await List(api, user));
    }

    [Fact]
    public async Task LyricsUpload_CouplesAWaitingSong_AndMovesItsModifiedTime()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseMediaFile song = await UploadSongWithTagLyrics(api, user, " ");
        Assert.Null(song.LyricsID);

        List<ResponseLyricsUpload> result = await Upload(api, user, ("x.lrc", "[ti:Song]\n[ar:Artist]\n[al:Album]\n[00:01.00]one"));

        ResponseMediaFile after = Assert.Single(await api.GetMediaFileList(user.Token));
        Assert.Equal(result.Single().Lyrics!.ID, after.LyricsID);
        Assert.Equal(1, result.Single().Lyrics!.SongCount);
        Assert.True(after.TimeModified > song.TimeModified);
    }

    [Fact]
    public async Task Unauthenticated_IsUnauthorized()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetLyricsList(null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.UploadLyrics(null, ("a.lrc", Text("x")))).StatusCode);
    }

    [Fact]
    public async Task Upload_AnOversizedFile_IsRefused_AndNothingIsStored()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        HttpResponseMessage response = await api.UploadLyrics(user.Token, ("small.lrc", Text("words")), ("big.lrc", new byte[600 * 1024]));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Empty(await List(api, user));
    }

    [Fact]
    public async Task Upload_TooManyFiles_IsABadRequest_AndNothingIsStored()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        HttpResponseMessage response = await api.UploadLyrics(user.Token, [.. Enumerable.Range(1, 51).Select(x => ($"{x}.lrc", Text($"words {x}")))]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await List(api, user));
    }

    [Fact]
    public async Task Upload_NoFiles_IsABadRequest()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        Assert.Equal(HttpStatusCode.BadRequest, (await api.UploadLyrics(user.Token)).StatusCode);
    }

    [Fact]
    public async Task Delete_WithAnEmptySet_IsABadRequest()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        Assert.Equal(HttpStatusCode.BadRequest, (await api.DeleteLyrics(user.Token, DeleteBody())).StatusCode);
    }
}
