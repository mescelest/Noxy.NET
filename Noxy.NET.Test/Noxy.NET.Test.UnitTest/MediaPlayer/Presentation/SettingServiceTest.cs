using System.Net;
using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Setting;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SettingServiceTest
{
    private static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // An integer setting the server does not declare: the service keeps whatever it is given.
    private const string SampleKey = "SampleInteger";

    private readonly FakeApiClient _api = new();
    private readonly FakeMetadataStore _store = new();
    private readonly SettingService _service;

    public SettingServiceTest()
    {
        _service = new(_api, _store.Setting);
    }

    private static ResponseSetting Setting(string key, object value, SettingValueTypeEnum valueType, DateTime? timeModified = null)
    {
        return new() { Key = key, ValueType = valueType, Value = JsonSerializer.SerializeToElement(value), TimeModified = timeModified ?? Start };
    }

    private static ResponseSetting Sample(int value, DateTime? timeModified = null)
    {
        return Setting(SampleKey, value, SettingValueTypeEnum.Integer, timeModified);
    }

    private async Task<int> StoredSample()
    {
        return (await _service.GetSettingList()).Single(x => x.Key == SampleKey).GetInteger();
    }

    private async Task Seed(params ResponseSetting[] settingList)
    {
        await _store.Setting.ReplaceList([.. settingList]);
    }

    #region -- Sync --

    [Fact]
    public async Task SyncSettingList_FirstRun_SendsNoETag_StoresTheListAndTheETag()
    {
        _api.SettingListHandler = _ => new(HttpStatusCode.OK, [Sample(40)], "\"s1\"");

        await _service.SyncSettingList();

        Assert.Equal([null], _api.SettingListETagList);
        Assert.Equal(40, (await _service.GetSettingList()).Single().GetInteger());
        Assert.Equal("\"s1\"", await _store.Setting.GetETag());
    }

    [Fact]
    public async Task SyncSettingList_On304_ChangesNothing()
    {
        await Seed(Sample(40));
        await _store.Setting.SetETag("\"s1\"");
        _api.SettingListHandler = _ => new(HttpStatusCode.NotModified, null, null);
        int changed = 0;
        _service.Changed += () => changed++;

        await _service.SyncSettingList();

        Assert.Equal(["\"s1\""], _api.SettingListETagList);
        Assert.Equal(40, (await _service.GetSettingList()).Single().GetInteger());
        Assert.Equal("\"s1\"", await _store.Setting.GetETag());
        Assert.Equal(0, changed);
    }

    [Fact]
    public async Task SyncSettingList_On200_ReplacesTheLocalList()
    {
        await Seed(Sample(40), Setting(SettingKey.Shuffle, "Random", SettingValueTypeEnum.Enum));
        await _store.Setting.SetETag("\"old\"");
        _api.SettingListHandler = _ => new(HttpStatusCode.OK, [Sample(70)], "\"new\"");

        await _service.SyncSettingList();

        ResponseSetting only = Assert.Single(await _service.GetSettingList());
        Assert.Equal(70, only.GetInteger());
        Assert.Equal("\"new\"", await _store.Setting.GetETag());
    }

    [Fact]
    public async Task SyncSettingList_WhenTheLocalListIsEmptyButAnETagIsStored_SendsNoETag()
    {
        await _store.Setting.SetETag("\"stale\"");
        _api.SettingListHandler = _ => new(HttpStatusCode.OK, [Sample(40)], "\"fresh\"");

        await _service.SyncSettingList();

        Assert.Equal([null], _api.SettingListETagList);
        Assert.Equal("\"fresh\"", await _store.Setting.GetETag());
    }

    [Fact]
    public async Task SyncSettingList_Force_SendsNoETag()
    {
        await Seed(Sample(40));
        await _store.Setting.SetETag("\"s1\"");
        _api.SettingListHandler = _ => new(HttpStatusCode.OK, [Sample(41)], "\"s2\"");

        await _service.SyncSettingList(true);

        Assert.Equal([null], _api.SettingListETagList);
        Assert.Equal(41, (await _service.GetSettingList()).Single().GetInteger());
    }

    [Theory]
    [InlineData(typeof(HttpRequestException))]
    [InlineData(typeof(ServerAddressMissingException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task SyncSettingList_WhenOffline_LeavesListAndETagAlone(Type failure)
    {
        await Seed(Sample(40));
        await _store.Setting.SetETag("\"s1\"");
        _api.SettingListHandler = _ => throw (Exception)(Activator.CreateInstance(failure) ?? throw new InvalidOperationException("No failure."));

        await _service.SyncSettingList();

        Assert.Equal(40, (await _service.GetSettingList()).Single().GetInteger());
        Assert.Equal("\"s1\"", await _store.Setting.GetETag());
    }

    [Fact]
    public async Task SyncSettingList_WhenTheServerAnswersWithAnError_Throws_AndLeavesTheListAlone()
    {
        await Seed(Sample(40));
        _api.SettingListHandler = _ => throw new ApiException(HttpStatusCode.InternalServerError, "Broken.");

        await Assert.ThrowsAsync<ApiException>(() => _service.SyncSettingList());

        Assert.Equal(40, (await _service.GetSettingList()).Single().GetInteger());
    }

    [Fact]
    public async Task Changed_IsRaisedAfterEachStoreWrite()
    {
        List<int> countList = [];
        _service.Changed += () => countList.Add(_store.Setting.GetList().GetAwaiter().GetResult().Count);
        _api.SettingListHandler = _ => new(HttpStatusCode.OK, [Sample(40)], "\"s1\"");
        _api.UpdateSettingHandler = (_, _) => Setting(SettingKey.MergeOnRename, true, SettingValueTypeEnum.Boolean);

        await _service.SyncSettingList();
        await _service.Update(SettingKey.MergeOnRename, JsonSerializer.SerializeToElement(true));
        await _service.ApplySettingUpdated(Sample(60, Start.AddMinutes(1)));

        // The update raises twice: the value shown at once and the answer of the server.
        Assert.Equal([1, 2, 2, 2], countList);
    }

    #endregion -- Sync --

    #region -- Update --

    [Fact]
    public async Task Update_SendsTheValue_SavesTheServersAnswer_AndRaisesChangedForTheGuessAndTheAnswer()
    {
        await Seed(Sample(40));
        _api.UpdateSettingHandler = (_, _) => Sample(55, Start.AddMinutes(1));
        int changed = 0;
        _service.Changed += () => changed++;

        await _service.Update(SampleKey, JsonSerializer.SerializeToElement(55));

        (string key, JsonElement sent) = Assert.Single(_api.UpdateSettingRequestList);
        Assert.Equal(SampleKey, key);
        Assert.Equal(55, sent.GetInt32());
        ResponseSetting stored = Assert.Single(await _service.GetSettingList());
        Assert.Equal(55, stored.GetInteger());
        Assert.Equal(Start.AddMinutes(1), stored.TimeModified);
        Assert.Equal(2, changed);
    }

    [Fact]
    public async Task Update_ShowsTheNewValueBeforeTheServerHasAnswered()
    {
        await Seed(Sample(40));
        int seenWhileWaiting = 0;
        _api.UpdateSettingHandler = (_, _) =>
        {
            seenWhileWaiting = _store.Setting.GetList().GetAwaiter().GetResult().Single().GetInteger();
            return Sample(55, Start.AddMinutes(1));
        };

        await _service.Update(SampleKey, JsonSerializer.SerializeToElement(55));

        Assert.Equal(55, seenWhileWaiting);
    }

    [Fact]
    public async Task Update_WhenItFails_APushThatArrivedMeanwhileIsNotUndone()
    {
        await Seed(Sample(40));
        _api.UpdateSettingHandler = (_, _) =>
        {
            _service.ApplySettingUpdated(Sample(70, Start.AddMinutes(2))).GetAwaiter().GetResult();
            throw new HttpRequestException("The network is down.");
        };

        await Assert.ThrowsAsync<HttpRequestException>(() => _service.Update(SampleKey, JsonSerializer.SerializeToElement(55)));

        Assert.Equal(70, await StoredSample());
    }

    [Fact]
    public async Task Update_WhenOffline_Throws_AndTheLocalValueIsUnchanged()
    {
        await Seed(Sample(40));
        _api.UpdateSettingHandler = (_, _) => throw new HttpRequestException("The network is down.");
        int changed = 0;
        _service.Changed += () => changed++;

        await Assert.ThrowsAsync<HttpRequestException>(() => _service.Update(SampleKey, JsonSerializer.SerializeToElement(55)));

        Assert.Equal(40, (await _service.GetSettingList()).Single().GetInteger());
        Assert.Equal(40, await StoredSample());
        Assert.Equal(2, changed);
    }

    [Fact]
    public async Task Update_WhenTheServerRefuses_ThrowsApiException_AndTheLocalValueIsUnchanged()
    {
        await Seed(Sample(40));
        _api.UpdateSettingHandler = (_, _) => throw new ApiException(HttpStatusCode.BadRequest, "The value is not valid for the setting Volume.");

        ApiException exception = await Assert.ThrowsAsync<ApiException>(() => _service.Update(SampleKey, JsonSerializer.SerializeToElement(500)));

        Assert.Equal(HttpStatusCode.BadRequest, exception.Status);
        Assert.Equal(40, await StoredSample());
    }

    [Fact]
    public async Task Update_OfASettingThatWasNeverStored_NeverShowsAPhantomValueWhenItFails()
    {
        _api.UpdateSettingHandler = (_, _) => throw new HttpRequestException("The network is down.");

        await Assert.ThrowsAsync<HttpRequestException>(() => _service.Update(SettingKey.KeepQueuedItems, JsonSerializer.SerializeToElement(true)));

        Assert.Empty(await _service.GetSettingList());
    }

    #endregion -- Update --

    #region -- Push --

    [Fact]
    public async Task ApplySettingUpdated_SavesIt_AndKeepsTheStoredETag()
    {
        await Seed(Sample(40, Start));
        await _store.Setting.SetETag("\"s1\"");

        await _service.ApplySettingUpdated(Sample(80, Start.AddMinutes(1)));

        Assert.Equal(80, (await _service.GetSettingList()).Single().GetInteger());
        Assert.Equal("\"s1\"", await _store.Setting.GetETag());
    }

    [Fact]
    public async Task ApplySettingUpdated_ForANewKey_AddsIt()
    {
        await Seed(Sample(40));

        await _service.ApplySettingUpdated(Setting(SettingKey.KeepQueuedItems, true, SettingValueTypeEnum.Boolean, Start.AddMinutes(1)));

        Assert.Equal([SampleKey, SettingKey.KeepQueuedItems], (await _service.GetSettingList()).Select(x => x.Key));
    }

    [Fact]
    public async Task ApplySettingUpdated_WithAnOlderOrEqualTimeModified_IsIgnored()
    {
        await Seed(Sample(40, Start));
        int changed = 0;
        _service.Changed += () => changed++;

        await _service.ApplySettingUpdated(Sample(10, Start.AddMinutes(-1)));
        await _service.ApplySettingUpdated(Sample(20, Start));

        Assert.Equal(40, (await _service.GetSettingList()).Single().GetInteger());
        Assert.Equal(0, changed);
    }

    #endregion -- Push --

    #region -- Typed getters --

    [Fact]
    public async Task GetShuffle_GetRepeat_ReturnTheStoredValueOrTheDefault()
    {
        Assert.Equal(ShuffleModeEnum.Off, await _service.GetShuffle());
        Assert.Equal(RepeatModeEnum.No, await _service.GetRepeat());

        await Seed(Setting(SettingKey.Shuffle, "SpreadArtists", SettingValueTypeEnum.Enum), Setting(SettingKey.Repeat, "Forever", SettingValueTypeEnum.Enum));

        Assert.Equal(ShuffleModeEnum.SpreadArtists, await _service.GetShuffle());
        Assert.Equal(RepeatModeEnum.Forever, await _service.GetRepeat());
    }

    [Fact]
    public async Task AStoredValueThatIsNotAKnownMember_FallsBackToTheDefault()
    {
        await Seed(Setting(SettingKey.Shuffle, "NotAMode", SettingValueTypeEnum.Enum));

        Assert.Equal(ShuffleModeEnum.Off, await _service.GetShuffle());
    }

    [Fact]
    public async Task GetKeepQueuedItems_ReturnsTheStoredValueOrTheDefault_AndFallsBackWhenTheKindIsWrong()
    {
        Assert.False(await _service.GetKeepQueuedItems());

        await Seed(Setting(SettingKey.KeepQueuedItems, true, SettingValueTypeEnum.Boolean));
        Assert.True(await _service.GetKeepQueuedItems());

        await Seed(Setting(SettingKey.KeepQueuedItems, "yes", SettingValueTypeEnum.Boolean));
        Assert.False(await _service.GetKeepQueuedItems());
    }


    [Fact]
    public async Task GetUpdateFileMetadata_DefaultsToFalse_ReadsAStoredTrue_AndIgnoresAWrongKind()
    {
        Assert.False(await _service.GetUpdateFileMetadata());

        await Seed(Setting(SettingKey.UpdateFileMetadata, true, SettingValueTypeEnum.Boolean));
        Assert.True(await _service.GetUpdateFileMetadata());

        await Seed(Setting(SettingKey.UpdateFileMetadata, "yes", SettingValueTypeEnum.Boolean));
        Assert.False(await _service.GetUpdateFileMetadata());
    }

    [Fact]
    public async Task GetNormalizeVolume_DefaultsToTrue_ReadsAStoredFalse_AndIgnoresAWrongKind()
    {
        Assert.True(await _service.GetNormalizeVolume());

        await Seed(Setting(SettingKey.NormalizeVolume, false, SettingValueTypeEnum.Boolean));
        Assert.False(await _service.GetNormalizeVolume());

        await Seed(Setting(SettingKey.NormalizeVolume, "no", SettingValueTypeEnum.Boolean));
        Assert.True(await _service.GetNormalizeVolume());
    }

    [Fact]
    public async Task GetLoudnessTarget_ReturnsTheStoredValueOrTheDefault_AndIgnoresOneOutsideTheRange()
    {
        Assert.Equal(-18, await _service.GetLoudnessTarget());

        await Seed(Setting(SettingKey.LoudnessTarget, -23, SettingValueTypeEnum.Integer));
        Assert.Equal(-23, await _service.GetLoudnessTarget());

        await Seed(Setting(SettingKey.LoudnessTarget, 0, SettingValueTypeEnum.Integer));
        Assert.Equal(-18, await _service.GetLoudnessTarget());
    }

    [Fact]
    public async Task GetCrossfadeSeconds_ReturnsTheStoredValueOrZero_AndIgnoresOneOutsideTheRange()
    {
        Assert.Equal(0, await _service.GetCrossfadeSeconds());

        await Seed(Setting(SettingKey.CrossfadeSeconds, 5, SettingValueTypeEnum.Integer));
        Assert.Equal(5, await _service.GetCrossfadeSeconds());

        await Seed(Setting(SettingKey.CrossfadeSeconds, 99, SettingValueTypeEnum.Integer));
        Assert.Equal(0, await _service.GetCrossfadeSeconds());
    }

    [Fact]
    public async Task GetLyricsStepMilliseconds_ReturnsTheStoredValueOrTheDefault_AndIgnoresOneOutsideTheRange()
    {
        Assert.Equal(1000, await _service.GetLyricsStepMilliseconds());

        await Seed(Setting(SettingKey.LyricsStepMilliseconds, 500, SettingValueTypeEnum.Integer));
        Assert.Equal(500, await _service.GetLyricsStepMilliseconds());

        await Seed(Setting(SettingKey.LyricsStepMilliseconds, 5, SettingValueTypeEnum.Integer));
        Assert.Equal(1000, await _service.GetLyricsStepMilliseconds());
    }

    [Fact]
    public async Task GetLyricsFineStepMilliseconds_ReturnsTheStoredValueOrTheDefault_AndIgnoresOneOutsideTheRange()
    {
        Assert.Equal(100, await _service.GetLyricsFineStepMilliseconds());

        await Seed(Setting(SettingKey.LyricsFineStepMilliseconds, 50, SettingValueTypeEnum.Integer));
        Assert.Equal(50, await _service.GetLyricsFineStepMilliseconds());

        await Seed(Setting(SettingKey.LyricsFineStepMilliseconds, 5000, SettingValueTypeEnum.Integer));
        Assert.Equal(100, await _service.GetLyricsFineStepMilliseconds());
    }

    [Fact]
    public async Task GetLyricsStampDecimals_ReturnsTheStoredValueOrTheDefault_AndIgnoresOneOutsideTheRange()
    {
        Assert.Equal(1, await _service.GetLyricsStampDecimals());

        await Seed(Setting(SettingKey.LyricsStampDecimals, 0, SettingValueTypeEnum.Integer));
        Assert.Equal(0, await _service.GetLyricsStampDecimals());

        await Seed(Setting(SettingKey.LyricsStampDecimals, 3, SettingValueTypeEnum.Integer));
        Assert.Equal(1, await _service.GetLyricsStampDecimals());
    }

    [Fact]
    public async Task GetSongExportPattern_ReturnsTheStoredTextOrTheDefault_AndIgnoresAnEmptyOrTooLongOne()
    {
        Assert.Equal("{title}", await _service.GetSongExportPattern());

        await Seed(Setting(SettingKey.SongExportPattern, "{artist}/{album}/{title}", SettingValueTypeEnum.Text));
        Assert.Equal("{artist}/{album}/{title}", await _service.GetSongExportPattern());

        await Seed(Setting(SettingKey.SongExportPattern, "  ", SettingValueTypeEnum.Text));
        Assert.Equal("{title}", await _service.GetSongExportPattern());

        await Seed(Setting(SettingKey.SongExportPattern, new string('x', 201), SettingValueTypeEnum.Text));
        Assert.Equal("{title}", await _service.GetSongExportPattern());
    }

    [Fact]
    public async Task GetLyricsExportPattern_ReturnsTheStoredTextOrTheDefault()
    {
        Assert.Equal("{artist} - {title}", await _service.GetLyricsExportPattern());

        await Seed(Setting(SettingKey.LyricsExportPattern, "{title}", SettingValueTypeEnum.Text));
        Assert.Equal("{title}", await _service.GetLyricsExportPattern());
    }

    [Fact]
    public async Task GetSearchDelayMilliseconds_NoStoredValue_Returns300()
    {
        Assert.Equal(300, await _service.GetSearchDelayMilliseconds());

        await Seed(Setting(SettingKey.SearchDelayMilliseconds, 0, SettingValueTypeEnum.Integer));
        Assert.Equal(0, await _service.GetSearchDelayMilliseconds());

        await Seed(Setting(SettingKey.SearchDelayMilliseconds, 750, SettingValueTypeEnum.Integer));
        Assert.Equal(750, await _service.GetSearchDelayMilliseconds());
    }

    [Fact]
    public async Task GetSearchDelayMilliseconds_OutOfRange_Returns300()
    {
        await Seed(Setting(SettingKey.SearchDelayMilliseconds, 2001, SettingValueTypeEnum.Integer));
        Assert.Equal(300, await _service.GetSearchDelayMilliseconds());

        await Seed(Setting(SettingKey.SearchDelayMilliseconds, -1, SettingValueTypeEnum.Integer));
        Assert.Equal(300, await _service.GetSearchDelayMilliseconds());
    }

    [Fact]
    public async Task GetSearchHotkey_NoStoredValue_ReturnsCtrlKeyK()
    {
        Assert.Equal("Ctrl+KeyK", await _service.GetSearchHotkey());

        await Seed(Setting(SettingKey.SearchHotkey, "Alt+KeyF", SettingValueTypeEnum.Text));
        Assert.Equal("Alt+KeyF", await _service.GetSearchHotkey());
    }

    [Fact]
    public async Task GetSearchHotkey_BlankOrTooLong_ReturnsCtrlKeyK()
    {
        await Seed(Setting(SettingKey.SearchHotkey, "  ", SettingValueTypeEnum.Text));
        Assert.Equal("Ctrl+KeyK", await _service.GetSearchHotkey());

        await Seed(Setting(SettingKey.SearchHotkey, new string('x', 41), SettingValueTypeEnum.Text));
        Assert.Equal("Ctrl+KeyK", await _service.GetSearchHotkey());
    }

    [Fact]
    public async Task GetPrefetchCount_ReturnsTheStoredValueOrTheDefault()
    {
        Assert.Equal(3, await _service.GetPrefetchCount());

        await Seed(Setting(SettingKey.PrefetchCount, 0, SettingValueTypeEnum.Integer));
        Assert.Equal(0, await _service.GetPrefetchCount());

        await Seed(Setting(SettingKey.PrefetchCount, 10, SettingValueTypeEnum.Integer));
        Assert.Equal(10, await _service.GetPrefetchCount());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    [InlineData(1000000)]
    public async Task GetPrefetchCount_FallsBackToTheDefault_ForAStoredValueOutsideTheRange(int stored)
    {
        await Seed(Setting(SettingKey.PrefetchCount, stored, SettingValueTypeEnum.Integer));

        Assert.Equal(3, await _service.GetPrefetchCount());
    }

    [Fact]
    public async Task GetPrefetchCount_FallsBackToTheDefault_WhenTheKindIsWrong()
    {
        await Seed(Setting(SettingKey.PrefetchCount, "many", SettingValueTypeEnum.Integer));

        Assert.Equal(3, await _service.GetPrefetchCount());
    }

    [Fact]
    public async Task GetUnmuteVolume_ReturnsTheStoredValueOrTheDefault()
    {
        Assert.Equal(50, await _service.GetUnmuteVolume());

        await Seed(Setting(SettingKey.UnmuteVolume, 1, SettingValueTypeEnum.Integer));
        Assert.Equal(1, await _service.GetUnmuteVolume());

        await Seed(Setting(SettingKey.UnmuteVolume, 100, SettingValueTypeEnum.Integer));
        Assert.Equal(100, await _service.GetUnmuteVolume());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-5)]
    public async Task GetUnmuteVolume_FallsBackToTheDefault_ForAStoredValueOutsideTheRange(int stored)
    {
        await Seed(Setting(SettingKey.UnmuteVolume, stored, SettingValueTypeEnum.Integer));

        Assert.Equal(50, await _service.GetUnmuteVolume());
    }

    [Fact]
    public async Task GetUnmuteVolume_FallsBackToTheDefault_WhenTheKindIsWrong()
    {
        await Seed(Setting(SettingKey.UnmuteVolume, "loud", SettingValueTypeEnum.Integer));

        Assert.Equal(50, await _service.GetUnmuteVolume());
    }

    [Fact]
    public async Task GetVolumeWheelStep_ReturnsTheStoredValueOrTheDefault()
    {
        Assert.Equal(5, await _service.GetVolumeWheelStep());

        await Seed(Setting(SettingKey.VolumeWheelStep, 1, SettingValueTypeEnum.Integer));
        Assert.Equal(1, await _service.GetVolumeWheelStep());

        await Seed(Setting(SettingKey.VolumeWheelStep, 25, SettingValueTypeEnum.Integer));
        Assert.Equal(25, await _service.GetVolumeWheelStep());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(26)]
    [InlineData(-5)]
    public async Task GetVolumeWheelStep_FallsBackToTheDefault_ForAStoredValueOutsideTheRange(int stored)
    {
        await Seed(Setting(SettingKey.VolumeWheelStep, stored, SettingValueTypeEnum.Integer));

        Assert.Equal(5, await _service.GetVolumeWheelStep());
    }

    [Fact]
    public async Task GetVolumeWheelStep_FallsBackToTheDefault_WhenTheKindIsWrong()
    {
        await Seed(Setting(SettingKey.VolumeWheelStep, "fast", SettingValueTypeEnum.Integer));

        Assert.Equal(5, await _service.GetVolumeWheelStep());
    }

    #endregion -- Typed getters --

    #region -- Review fixes --

    [Fact]
    public async Task AStoredValueOfTheWrongKind_FallsBackToTheDefault_InsteadOfThrowing()
    {
        await Seed(Setting(SettingKey.Shuffle, 3, SettingValueTypeEnum.Enum), Setting(SettingKey.Repeat, true, SettingValueTypeEnum.Enum));


        Assert.Equal(ShuffleModeEnum.Off, await _service.GetShuffle());
        Assert.Equal(RepeatModeEnum.No, await _service.GetRepeat());
    }

    [Fact]
    public async Task Update_WhenAPushNewerThanTheAnswerArrivesMeanwhile_KeepsThePush_AndRaisesOnlyForTheGuessAndThePush()
    {
        await Seed(Sample(20));
        _api.UpdateSettingHandler = (_, _) =>
        {
            _service.ApplySettingUpdated(Sample(50, Start.AddMinutes(5))).GetAwaiter().GetResult();
            return Sample(30, Start.AddMinutes(1));
        };
        int changed = 0;
        _service.Changed += () => changed++;

        await _service.Update(SampleKey, JsonSerializer.SerializeToElement(30));

        Assert.Equal(50, await StoredSample());
        Assert.Equal(2, changed);
    }

    #endregion -- Review fixes --
}
