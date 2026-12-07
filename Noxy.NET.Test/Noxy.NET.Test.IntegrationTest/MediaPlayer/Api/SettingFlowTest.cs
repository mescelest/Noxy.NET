using System.Net;
using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Domain.Responses.Setting;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class SettingFlowTest
{
    private static async Task<List<ResponseSetting>> GetList(MediaApiClient api, ApiAccount user)
    {
        HttpResponseMessage response = await api.GetPath(user.Token, "/Settings");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJson<List<ResponseSetting>>();
    }

    private static async Task<HttpResponseMessage> Patch(MediaApiClient api, ApiAccount user, string key, string json)
    {
        return await api.SendJson(user.Token, HttpMethod.Patch, $"/Settings/{key}", json);
    }

    private static JsonElement Value(ResponseSetting setting)
    {
        return JsonSerializer.SerializeToElement(setting.Value);
    }

    [Fact]
    public async Task Get_ForANewUser_ReturnsTheDefaultsInOrderWithTheirTypes_AStrongETag_AndNothingIsSaved()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        HttpResponseMessage response = await api.GetPath(user.Token, "/Settings");
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        List<ResponseSetting> list = JsonSerializer.Deserialize<List<ResponseSetting>>(body, JsonSerializerOptions.Web) ?? [];

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches("^\"[0-9a-f]{64}\"$", response.GetETag());
        Assert.Equal(
        [
            SettingKey.Shuffle, SettingKey.Repeat, SettingKey.MergeOnRename, SettingKey.KeepQueuedItems, SettingKey.SessionJoinMode, SettingKey.PrefetchCount, SettingKey.UpdateFileMetadata, SettingKey.UnmuteVolume, SettingKey.VolumeWheelStep,
            SettingKey.NormalizeVolume,
            SettingKey.LoudnessTarget, SettingKey.CrossfadeSeconds, SettingKey.LyricsStepMilliseconds, SettingKey.LyricsFineStepMilliseconds, SettingKey.SongExportPattern, SettingKey.LyricsExportPattern, SettingKey.LyricsTextSize,
            SettingKey.LyricsStampDecimals, SettingKey.SearchDelayMilliseconds, SettingKey.SearchHotkey
        ], list.Select(x => x.Key).ToList());
        Assert.Equal(
            [
                SettingValueTypeEnum.Enum, SettingValueTypeEnum.Enum, SettingValueTypeEnum.Boolean, SettingValueTypeEnum.Boolean, SettingValueTypeEnum.Enum, SettingValueTypeEnum.Integer, SettingValueTypeEnum.Boolean, SettingValueTypeEnum.Integer,
                SettingValueTypeEnum.Integer,
                SettingValueTypeEnum.Boolean, SettingValueTypeEnum.Integer, SettingValueTypeEnum.Integer, SettingValueTypeEnum.Integer, SettingValueTypeEnum.Integer, SettingValueTypeEnum.Text, SettingValueTypeEnum.Text, SettingValueTypeEnum.Integer,
                SettingValueTypeEnum.Integer, SettingValueTypeEnum.Integer, SettingValueTypeEnum.Text
            ],
            list.Select(x => x.ValueType).ToList());
        Assert.Equal(["Off", "No", "False", "False", "Join", "3", "True", "50", "5", "True", "-18", "0", "1000", "100", "{title}", "{artist} - {title}", "100", "1", "300", "Ctrl+KeyK"], list.Select(x => Value(x).ToString()).ToList());
        Assert.Contains("\"valueType\":\"Enum\"", body);
        Assert.All(list, x => Assert.Equal(DateTime.UnixEpoch, x.TimeModified));
    }

    [Fact]
    public async Task Patch_ATextSetting_SavesTheTrimmedText_AndAnEmptyOrTooLongOneIsRefused()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        HttpResponseMessage saved = await Patch(api, user, SettingKey.SongExportPattern, """{"value":"  {artist}/{album}/{title} "}""");
        HttpResponseMessage empty = await Patch(api, user, SettingKey.LyricsExportPattern, """{"value":"   "}""");
        HttpResponseMessage tooLong = await Patch(api, user, SettingKey.LyricsExportPattern, JsonSerializer.Serialize(new { value = new string('x', 201) }));
        HttpResponseMessage number = await Patch(api, user, SettingKey.LyricsExportPattern, """{"value":5}""");
        ResponseSetting answer = await saved.ReadJson<ResponseSetting>();
        List<ResponseSetting> list = await GetList(api, user);

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(SettingValueTypeEnum.Text, answer.ValueType);
        Assert.Equal("{artist}/{album}/{title}", Value(answer).GetString());
        Assert.Equal("{artist}/{album}/{title}", Value(list.Single(x => x.Key == SettingKey.SongExportPattern)).GetString());
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, number.StatusCode);
        Assert.Equal("{artist} - {title}", Value(list.Single(x => x.Key == SettingKey.LyricsExportPattern)).GetString());
    }

    [Fact]
    public async Task Patch_TheLyricsSteps_SaveAndAreRefusedOutsideTheirRange()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        HttpResponseMessage step = await Patch(api, user, SettingKey.LyricsStepMilliseconds, """{"value":500}""");
        HttpResponseMessage fine = await Patch(api, user, SettingKey.LyricsFineStepMilliseconds, """{"value":50}""");
        HttpResponseMessage tooSmall = await Patch(api, user, SettingKey.LyricsStepMilliseconds, """{"value":5}""");
        HttpResponseMessage tooBig = await Patch(api, user, SettingKey.LyricsFineStepMilliseconds, """{"value":1001}""");
        List<ResponseSetting> list = await GetList(api, user);

        Assert.Equal(HttpStatusCode.OK, step.StatusCode);
        Assert.Equal(HttpStatusCode.OK, fine.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooSmall.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooBig.StatusCode);
        Assert.Equal(500, Value(list.Single(x => x.Key == SettingKey.LyricsStepMilliseconds)).GetInt32());
        Assert.Equal(50, Value(list.Single(x => x.Key == SettingKey.LyricsFineStepMilliseconds)).GetInt32());
    }

    [Fact]
    public async Task Patch_EachSetting_SavesAndReadsBack_AndTheOthersStayDefault()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        string defaultETag = (await api.GetPath(user.Token, "/Settings")).GetETag();

        HttpResponseMessage repeat = await Patch(api, user, SettingKey.Repeat, """{"value":"Forever"}""");
        HttpResponseMessage shuffle = await Patch(api, user, SettingKey.Shuffle, """{"value":"SpreadArtists"}""");
        HttpResponseMessage merge = await Patch(api, user, SettingKey.MergeOnRename, """{"value":true}""");
        HttpResponseMessage keep = await Patch(api, user, SettingKey.KeepQueuedItems, """{"value":true}""");
        HttpResponseMessage joinMode = await Patch(api, user, SettingKey.SessionJoinMode, """{"value":"Own"}""");
        HttpResponseMessage prefetch = await Patch(api, user, SettingKey.PrefetchCount, """{"value":5}""");
        HttpResponseMessage update = await Patch(api, user, SettingKey.UpdateFileMetadata, """{"value":false}""");
        HttpResponseMessage unmute = await Patch(api, user, SettingKey.UnmuteVolume, """{"value":80}""");
        HttpResponseMessage wheel = await Patch(api, user, SettingKey.VolumeWheelStep, """{"value":10}""");
        HttpResponseMessage normalize = await Patch(api, user, SettingKey.NormalizeVolume, """{"value":false}""");
        HttpResponseMessage target = await Patch(api, user, SettingKey.LoudnessTarget, """{"value":-20}""");
        HttpResponseMessage crossfade = await Patch(api, user, SettingKey.CrossfadeSeconds, """{"value":4}""");
        HttpResponseMessage lyricsStep = await Patch(api, user, SettingKey.LyricsStepMilliseconds, """{"value":2000}""");
        HttpResponseMessage lyricsFine = await Patch(api, user, SettingKey.LyricsFineStepMilliseconds, """{"value":20}""");
        HttpResponseMessage songPattern = await Patch(api, user, SettingKey.SongExportPattern, """{"value":"{artist}/{title}"}""");
        HttpResponseMessage lyricsPattern = await Patch(api, user, SettingKey.LyricsExportPattern, """{"value":"{title}"}""");
        HttpResponseMessage lyricsSize = await Patch(api, user, SettingKey.LyricsTextSize, """{"value":150}""");
        HttpResponseMessage lyricsDecimals = await Patch(api, user, SettingKey.LyricsStampDecimals, """{"value":2}""");
        HttpResponseMessage searchDelay = await Patch(api, user, SettingKey.SearchDelayMilliseconds, """{"value":500}""");
        HttpResponseMessage searchHotkey = await Patch(api, user, SettingKey.SearchHotkey, """{"value":"Alt+KeyF"}""");
        HttpResponseMessage listResponse = await api.GetPath(user.Token, "/Settings");
        List<ResponseSetting> list = await listResponse.ReadJson<List<ResponseSetting>>();

        Assert.All([repeat, shuffle, merge, keep, joinMode, prefetch, update, unmute, wheel, normalize, target, crossfade, lyricsStep, lyricsFine, songPattern, lyricsPattern, lyricsSize, lyricsDecimals, searchDelay, searchHotkey],
            x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
        Assert.Equal("SpreadArtists", Value(list.Single(x => x.Key == SettingKey.Shuffle)).GetString());
        Assert.Equal("Forever", Value(list.Single(x => x.Key == SettingKey.Repeat)).GetString());
        Assert.True(Value(list.Single(x => x.Key == SettingKey.KeepQueuedItems)).GetBoolean());
        Assert.True(Value(list.Single(x => x.Key == SettingKey.MergeOnRename)).GetBoolean());
        Assert.Equal("Own", Value(list.Single(x => x.Key == SettingKey.SessionJoinMode)).GetString());
        Assert.Equal(5, Value(list.Single(x => x.Key == SettingKey.PrefetchCount)).GetInt32());
        Assert.False(Value(list.Single(x => x.Key == SettingKey.UpdateFileMetadata)).GetBoolean());
        Assert.Equal(80, Value(list.Single(x => x.Key == SettingKey.UnmuteVolume)).GetInt32());
        Assert.Equal(10, Value(list.Single(x => x.Key == SettingKey.VolumeWheelStep)).GetInt32());
        Assert.False(Value(list.Single(x => x.Key == SettingKey.NormalizeVolume)).GetBoolean());
        Assert.Equal(-20, Value(list.Single(x => x.Key == SettingKey.LoudnessTarget)).GetInt32());
        Assert.Equal(4, Value(list.Single(x => x.Key == SettingKey.CrossfadeSeconds)).GetInt32());
        Assert.Equal(2000, Value(list.Single(x => x.Key == SettingKey.LyricsStepMilliseconds)).GetInt32());
        Assert.Equal(20, Value(list.Single(x => x.Key == SettingKey.LyricsFineStepMilliseconds)).GetInt32());
        Assert.Equal("{artist}/{title}", Value(list.Single(x => x.Key == SettingKey.SongExportPattern)).GetString());
        Assert.Equal("{title}", Value(list.Single(x => x.Key == SettingKey.LyricsExportPattern)).GetString());
        Assert.Equal(150, Value(list.Single(x => x.Key == SettingKey.LyricsTextSize)).GetInt32());
        Assert.Equal(2, Value(list.Single(x => x.Key == SettingKey.LyricsStampDecimals)).GetInt32());
        Assert.Equal(500, Value(list.Single(x => x.Key == SettingKey.SearchDelayMilliseconds)).GetInt32());
        Assert.Equal("Alt+KeyF", Value(list.Single(x => x.Key == SettingKey.SearchHotkey)).GetString());
        Assert.All(list, x => Assert.True(x.TimeModified > DateTime.UnixEpoch));
        Assert.NotEqual(defaultETag, listResponse.GetETag());
    }

    [Fact]
    public async Task Patch_OneSetting_LeavesTheOthersUntouched_AndChangesTheETag()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await Patch(api, user, SettingKey.Repeat, """{"value":"Once"}""");
        string before = (await api.GetPath(user.Token, "/Settings")).GetETag();

        await Patch(api, user, SettingKey.MergeOnRename, """{"value":true}""");

        List<ResponseSetting> list = await GetList(api, user);
        Assert.Equal("Once", Value(list.Single(x => x.Key == SettingKey.Repeat)).GetString());
        Assert.Equal("Off", Value(list.Single(x => x.Key == SettingKey.Shuffle)).GetString());
        Assert.NotEqual(before, (await api.GetPath(user.Token, "/Settings")).GetETag());
    }

    [Fact]
    public async Task Get_AMatchingIfNoneMatch_Gets304WithAnEmptyBody()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await Patch(api, user, SettingKey.Shuffle, """{"value":"Random"}""");
        string eTag = (await api.GetPath(user.Token, "/Settings")).GetETag();
        using HttpRequestMessage conditional = new(HttpMethod.Get, "/Settings");
        conditional.Headers.Authorization = new("Bearer", user.Token);
        conditional.Headers.TryAddWithoutValidation("If-None-Match", eTag);

        HttpResponseMessage response = await factory.CreateClient().SendAsync(conditional, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotModified, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal(eTag, response.GetETag());
    }

    [Theory]
    [InlineData(SettingKey.Repeat, """{"value":"Sometimes"}""")]
    [InlineData(SettingKey.Repeat, """{"value":"forever"}""")]
    [InlineData(SettingKey.Repeat, """{"value":1}""")]
    [InlineData(SettingKey.Shuffle, """{"value":true}""")]
    [InlineData(SettingKey.MergeOnRename, """{"value":"true"}""")]
    [InlineData(SettingKey.MergeOnRename, """{"value":1}""")]
    [InlineData(SettingKey.KeepQueuedItems, """{"value":"yes"}""")]
    [InlineData(SettingKey.KeepQueuedItems, """{"value":1}""")]
    [InlineData(SettingKey.PrefetchCount, """{"value":-1}""")]
    [InlineData(SettingKey.PrefetchCount, """{"value":11}""")]
    [InlineData(SettingKey.PrefetchCount, """{"value":2147483648}""")]
    [InlineData(SettingKey.PrefetchCount, """{"value":2.5}""")]
    [InlineData(SettingKey.PrefetchCount, """{"value":"5"}""")]
    [InlineData(SettingKey.UnmuteVolume, """{"value":0}""")]
    [InlineData(SettingKey.UnmuteVolume, """{"value":101}""")]
    [InlineData(SettingKey.UnmuteVolume, """{"value":"50"}""")]
    [InlineData(SettingKey.VolumeWheelStep, """{"value":0}""")]
    [InlineData(SettingKey.VolumeWheelStep, """{"value":26}""")]
    [InlineData(SettingKey.VolumeWheelStep, """{"value":"5"}""")]
    [InlineData(SettingKey.Shuffle, "{}")]
    [InlineData(SettingKey.Shuffle, "[]")]
    [InlineData(SettingKey.Shuffle, "40")]
    [InlineData(SettingKey.Shuffle, """{"value":""")]
    public async Task Patch_ABadValueOrBody_Is400_AndNothingChanges(string key, string json)
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        string before = (await api.GetPath(user.Token, "/Settings")).GetETag();

        HttpResponseMessage response = await Patch(api, user, key, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(before, (await api.GetPath(user.Token, "/Settings")).GetETag());
    }

    [Theory]
    [InlineData("shuffle")]
    [InlineData("SHUFFLE")]
    [InlineData("Volume")]
    [InlineData("Nope")]
    public async Task Patch_AnUnknownOrWrongCaseKey_Is404(string key)
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        Assert.Equal(HttpStatusCode.NotFound, (await Patch(api, user, key, """{"value":40}""")).StatusCode);
    }

    [Fact]
    public async Task KeepQueuedItems_StoresPushesAndReadsBack_AndTheSameValueAgainPushesNothing()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await using LibraryHubListener hub = await LibraryHubListener.Connect(factory, user.Token);
        HttpResponseMessage first = await Patch(api, user, SettingKey.KeepQueuedItems, """{"value":true}""");
        await Patch(api, user, SettingKey.KeepQueuedItems, """{"value":true}""");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        ResponseSetting pushed = await hub.NextSettingUpdated();
        Assert.Equal(SettingKey.KeepQueuedItems, pushed.Key);
        Assert.True(Value(pushed).GetBoolean());
        Assert.Equal(1, await hub.CountReceivedAfter(TimeSpan.FromMilliseconds(500)));
        Assert.True(Value((await GetList(api, user)).Single(x => x.Key == SettingKey.KeepQueuedItems)).GetBoolean());
    }

    [Fact]
    public async Task Patch_TheSameValueTwice_PushesOnce_AndTheDefaultForAUserWithNoRowPushesNothing()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await using LibraryHubListener hub = await LibraryHubListener.Connect(factory, user.Token);

        await Patch(api, user, SettingKey.Shuffle, """{"value":"Off"}""");
        await Patch(api, user, SettingKey.Shuffle, """{"value":"Random"}""");
        await Patch(api, user, SettingKey.Shuffle, """{"value":"Random"}""");

        ResponseSetting pushed = await hub.NextSettingUpdated();
        Assert.Equal("Random", Value(pushed).GetString());
        Assert.Equal(1, await hub.CountReceivedAfter(TimeSpan.FromMilliseconds(500)));
    }

    [Fact]
    public async Task Patch_PushesSettingUpdatedToTheOwnerOnly()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ApiAccount other = await api.SignUp("b@example.com");
        await using LibraryHubListener ownerHub = await LibraryHubListener.Connect(factory, user.Token);
        await using LibraryHubListener otherHub = await LibraryHubListener.Connect(factory, other.Token);

        await Patch(api, user, SettingKey.Repeat, """{"value":"Forever"}""");

        ResponseSetting pushed = await ownerHub.NextSettingUpdated();
        Assert.Equal((SettingKey.Repeat, "Forever"), (pushed.Key, Value(pushed).GetString()));
        Assert.True(await otherHub.ReceivesNothingWithin(TimeSpan.FromMilliseconds(500)));
    }

    [Fact]
    public async Task TheSettingsOfAUser_AreNeverVisibleOrChangeableByAnother_AndNeedAToken()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ApiAccount other = await api.SignUp("b@example.com");
        await Patch(api, user, SettingKey.Shuffle, """{"value":"Random"}""");

        List<ResponseSetting> theirs = await GetList(api, other);

        Assert.Equal("Off", Value(theirs.Single(x => x.Key == SettingKey.Shuffle)).GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetPath(null, "/Settings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.SendJson(null, HttpMethod.Patch, $"/Settings/{SettingKey.Shuffle}", """{"value":"Random"}""")).StatusCode);
        Assert.Equal("Random", Value((await GetList(api, user)).Single(x => x.Key == SettingKey.Shuffle)).GetString());
    }

    [Fact]
    public async Task ACollidingRename_Is409WhileMergeOnRenameIsUnsaved_AndMergesAfterItIsSet()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponseArtist first = await (await api.SendJson(user.Token, HttpMethod.Post, "/Artist", """{"name":"A"}""")).ReadJson<ResponseArtist>();
        ResponseArtist second = await (await api.SendJson(user.Token, HttpMethod.Post, "/Artist", """{"name":"B"}""")).ReadJson<ResponseArtist>();

        HttpResponseMessage conflict = await api.SendJson(user.Token, HttpMethod.Patch, $"/Artist/{second.ID}", """{"name":"A"}""");
        await Patch(api, user, SettingKey.MergeOnRename, """{"value":true}""");
        HttpResponseMessage merged = await api.SendJson(user.Token, HttpMethod.Patch, $"/Artist/{second.ID}", """{"name":"A"}""");

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(HttpStatusCode.OK, merged.StatusCode);
        Assert.Equal(first.ID, (await merged.ReadJson<ResponseArtist>()).ID);
        Assert.Equal(first.ID, Assert.Single(await (await api.GetPath(user.Token, "/Artist")).ReadJson<List<ResponseArtist>>()).ID);
    }
}
