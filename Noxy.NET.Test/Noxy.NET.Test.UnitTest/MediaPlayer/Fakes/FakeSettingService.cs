using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Setting;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeSettingService : ISettingService
{
    public event Action? Changed;

    public List<ResponseSetting> SettingList { get; } = [];

    // What the typed getters answer, as the stored value or the default would.
    public ShuffleModeEnum Shuffle { get; set; } = ShuffleModeEnum.Off;

    public RepeatModeEnum Repeat { get; set; } = RepeatModeEnum.No;

    public bool KeepQueuedItems { get; set; }

    public SessionJoinModeEnum SessionJoinMode { get; set; } = SessionJoinModeEnum.Join;

    public bool UpdateFileMetadata { get; set; }

    public int PrefetchCount { get; set; } = 3;

    public int UnmuteVolume { get; set; } = 50;

    public int VolumeWheelStep { get; set; } = 5;

    public bool NormalizeVolume { get; set; } = true;

    public int LoudnessTarget { get; set; } = -18;

    public int CrossfadeSeconds { get; set; }

    public int LyricsStepMilliseconds { get; set; } = 1000;

    public int LyricsFineStepMilliseconds { get; set; } = 100;

    public int LyricsTextSize { get; set; } = 100;

    public int LyricsStampDecimals { get; set; } = 2;

    public string SongExportPattern { get; set; } = "{title}";

    public string LyricsExportPattern { get; set; } = "{artist} - {title}";

    public int SearchDelayMilliseconds { get; set; } = 300;

    public string SearchHotkey { get; set; } = "Ctrl+KeyK";

    // Answers each Update call, or throws to script a failure. The default accepts it.
    public Func<string, JsonElement, Task> UpdateHandler { get; set; } = (_, _) => Task.CompletedTask;

    public List<(string Key, JsonElement Value)> UpdateRequestList { get; } = [];

    public List<bool> SyncRequestList { get; } = [];

    // Runs inside SyncSettingList, so a test can record what had happened by then.
    public Action? OnSyncSettingList { get; set; }

    // Thrown by SyncSettingList, after it is recorded, when set.
    public Exception? SyncSettingListException { get; set; }

    public List<ResponseSetting> AppliedList { get; } = [];

    public void RaiseChanged()
    {
        Changed?.Invoke();
    }

    public Task<List<ResponseSetting>> GetSettingList()
    {
        return Task.FromResult(SettingList.ToList());
    }

    public Task<ShuffleModeEnum> GetShuffle()
    {
        return Task.FromResult(Shuffle);
    }

    public Task<RepeatModeEnum> GetRepeat()
    {
        return Task.FromResult(Repeat);
    }

    public Task<SessionJoinModeEnum> GetSessionJoinMode()
    {
        return Task.FromResult(SessionJoinMode);
    }

    public Task<bool> GetKeepQueuedItems()
    {
        return Task.FromResult(KeepQueuedItems);
    }

    public Task<bool> GetUpdateFileMetadata()
    {
        return Task.FromResult(UpdateFileMetadata);
    }

    public Task<int> GetVolumeWheelStep()
    {
        return Task.FromResult(VolumeWheelStep);
    }

    public Task<int> GetUnmuteVolume()
    {
        return Task.FromResult(UnmuteVolume);
    }

    public Task<bool> GetNormalizeVolume()
    {
        return Task.FromResult(NormalizeVolume);
    }

    public Task<int> GetLoudnessTarget()
    {
        return Task.FromResult(LoudnessTarget);
    }

    public Task<int> GetCrossfadeSeconds()
    {
        return Task.FromResult(CrossfadeSeconds);
    }

    public Task<int> GetLyricsStepMilliseconds()
    {
        return Task.FromResult(LyricsStepMilliseconds);
    }

    public Task<int> GetLyricsFineStepMilliseconds()
    {
        return Task.FromResult(LyricsFineStepMilliseconds);
    }

    public Task<int> GetLyricsTextSize()
    {
        return Task.FromResult(LyricsTextSize);
    }

    public Task<int> GetLyricsStampDecimals()
    {
        return Task.FromResult(LyricsStampDecimals);
    }

    public Task<string> GetSongExportPattern()
    {
        return Task.FromResult(SongExportPattern);
    }

    public Task<int> GetSearchDelayMilliseconds()
    {
        return Task.FromResult(SearchDelayMilliseconds);
    }

    public Task<string> GetSearchHotkey()
    {
        return Task.FromResult(SearchHotkey);
    }

    public Task<string> GetLyricsExportPattern()
    {
        return Task.FromResult(LyricsExportPattern);
    }

    public Task<int> GetPrefetchCount()
    {
        return Task.FromResult(PrefetchCount);
    }

    public Task SyncSettingList(bool force = false)
    {
        SyncRequestList.Add(force);
        OnSyncSettingList?.Invoke();
        return SyncSettingListException is null ? Task.CompletedTask : throw SyncSettingListException;
    }

    public Task Update(string key, JsonElement value)
    {
        UpdateRequestList.Add((key, value));
        return UpdateHandler(key, value);
    }

    public Task ApplySettingUpdated(ResponseSetting setting)
    {
        AppliedList.Add(setting);
        return Task.CompletedTask;
    }
}
