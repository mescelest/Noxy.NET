using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Setting;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class SettingService : ISettingService
{
    private readonly IApiClient _clientApi;
    private readonly SyncedList<ResponseSetting, string> _settingList;

    public SettingService(IApiClient clientApi, IListStore<ResponseSetting, string> storeSetting)
    {
        _clientApi = clientApi;
        _settingList = new(storeSetting, clientApi.GetSettingList, x => x.Key, x => x.TimeModified);
        _settingList.Changed += RaiseChanged;
    }

    public event Action? Changed;

    public async Task<List<ResponseSetting>> GetSettingList()
    {
        return await _settingList.GetList();
    }

    public async Task<ShuffleModeEnum> GetShuffle()
    {
        return await GetEnum<ShuffleModeEnum>(SettingKey.Shuffle, SettingCatalog.Shuffle.DefaultValue);
    }

    public async Task<RepeatModeEnum> GetRepeat()
    {
        return await GetEnum<RepeatModeEnum>(SettingKey.Repeat, SettingCatalog.Repeat.DefaultValue);
    }

    // A stored value of the wrong kind counts as no value.
    public async Task<bool> GetKeepQueuedItems()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.KeepQueuedItems);
        try
        {
            if (setting is not null) return setting.GetBoolean();
        }
        catch (InvalidOperationException)
        {
            // Not a boolean: the default below.
        }

        return (bool)SettingCatalog.KeepQueuedItems.DefaultValue;
    }

    public async Task<SessionJoinModeEnum> GetSessionJoinMode()
    {
        return await GetEnum<SessionJoinModeEnum>(SettingKey.SessionJoinMode, SettingCatalog.SessionJoinMode.DefaultValue);
    }

    public async Task<bool> GetUpdateFileMetadata()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.UpdateFileMetadata);
        try
        {
            if (setting is not null) return setting.GetBoolean();
        }
        catch (InvalidOperationException)
        {
            // Not a boolean: the default below.
        }

        return (bool)SettingCatalog.UpdateFileMetadata.DefaultValue;
    }

    public async Task<int> GetPrefetchCount()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.PrefetchCount);
        try
        {
            if (setting is not null && setting.GetInteger() is var stored && stored >= SettingCatalog.PrefetchCount.Minimum && stored <= SettingCatalog.PrefetchCount.Maximum) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not a number: the default below.
        }

        return SettingCatalog.PrefetchCount.Default;
    }

    public async Task<bool> GetNormalizeVolume()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.NormalizeVolume);
        try
        {
            if (setting is not null) return setting.GetBoolean();
        }
        catch (InvalidOperationException)
        {
            // Not a boolean: the default below.
        }

        return (bool)SettingCatalog.NormalizeVolume.DefaultValue;
    }

    public async Task<int> GetLoudnessTarget()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.LoudnessTarget);
        try
        {
            if (setting is not null && setting.GetInteger() is var stored && stored >= SettingCatalog.LoudnessTarget.Minimum && stored <= SettingCatalog.LoudnessTarget.Maximum) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not a number: the default below.
        }

        return SettingCatalog.LoudnessTarget.Default;
    }

    public async Task<int> GetCrossfadeSeconds()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.CrossfadeSeconds);
        try
        {
            if (setting is not null && setting.GetInteger() is var stored && stored >= SettingCatalog.CrossfadeSeconds.Minimum && stored <= SettingCatalog.CrossfadeSeconds.Maximum) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not a number: the default below.
        }

        return SettingCatalog.CrossfadeSeconds.Default;
    }

    public async Task<int> GetLyricsStepMilliseconds()
    {
        return await GetNumber(SettingKey.LyricsStepMilliseconds, SettingCatalog.LyricsStepMilliseconds);
    }

    public async Task<int> GetLyricsFineStepMilliseconds()
    {
        return await GetNumber(SettingKey.LyricsFineStepMilliseconds, SettingCatalog.LyricsFineStepMilliseconds);
    }

    public async Task<int> GetLyricsTextSize()
    {
        return await GetNumber(SettingKey.LyricsTextSize, SettingCatalog.LyricsTextSize);
    }

    public async Task<int> GetLyricsStampDecimals()
    {
        return await GetNumber(SettingKey.LyricsStampDecimals, SettingCatalog.LyricsStampDecimals);
    }

    public async Task<string> GetSongExportPattern()
    {
        return await GetText(SettingKey.SongExportPattern, SettingCatalog.SongExportPattern);
    }

    public async Task<string> GetLyricsExportPattern()
    {
        return await GetText(SettingKey.LyricsExportPattern, SettingCatalog.LyricsExportPattern);
    }

    public async Task<int> GetSearchDelayMilliseconds()
    {
        return await GetNumber(SettingKey.SearchDelayMilliseconds, SettingCatalog.SearchDelayMilliseconds);
    }

    public async Task<string> GetSearchHotkey()
    {
        return await GetText(SettingKey.SearchHotkey, SettingCatalog.SearchHotkey);
    }

    // A stored value of the wrong kind or outside the range counts as no value.
    private async Task<int> GetNumber(string key, SettingDeclarationInteger declaration)
    {
        ResponseSetting? setting = await _settingList.Find(key);
        try
        {
            if (setting is not null && setting.GetInteger() is var stored && stored >= declaration.Minimum && stored <= declaration.Maximum) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not a number: the default below.
        }

        return declaration.Default;
    }

    // A stored text that is not text, is empty, or is longer than the maximum counts as no value.
    private async Task<string> GetText(string key, SettingDeclarationText declaration)
    {
        ResponseSetting? setting = await _settingList.Find(key);
        try
        {
            if (setting is not null && setting.GetText().Trim() is { Length: > 0 } stored && stored.Length <= declaration.MaxLength) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not text: the default below.
        }

        return declaration.Default;
    }

    public async Task<int> GetUnmuteVolume()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.UnmuteVolume);
        try
        {
            if (setting is not null && setting.GetInteger() is var stored && stored >= SettingCatalog.UnmuteVolume.Minimum && stored <= SettingCatalog.UnmuteVolume.Maximum) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not a number: the default below.
        }

        return SettingCatalog.UnmuteVolume.Default;
    }

    public async Task<int> GetVolumeWheelStep()
    {
        ResponseSetting? setting = await _settingList.Find(SettingKey.VolumeWheelStep);
        try
        {
            if (setting is not null && setting.GetInteger() is var stored && stored >= SettingCatalog.VolumeWheelStep.Minimum && stored <= SettingCatalog.VolumeWheelStep.Maximum) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not a number: the default below.
        }

        return SettingCatalog.VolumeWheelStep.Default;
    }

    public async Task SyncSettingList(bool force = false)
    {
        await _settingList.Sync(force);
    }

    // The value is shown at once and the server is asked after: the server stays the authority, so a refusal or a failed call puts the old value back and is thrown on.
    public async Task Update(string key, JsonElement value)
    {
        ResponseSetting? previous = await _settingList.Find(key);
        ResponseSetting? guess = GuessOf(key, value, previous);
        if (guess is not null) await _settingList.ApplyLocal(guess);

        ResponseSetting saved;
        try
        {
            saved = await _clientApi.UpdateSetting(key, value);
        }
        catch
        {
            if (guess is not null) await Undo(guess, previous);

            throw;
        }

        // A newer value may have arrived by push while the write was on its way: the older answer must not overwrite it.
        await _settingList.ApplyUpdated(saved, true);
    }

    // The setting as it will be if the server accepts the value. It keeps the time of the one it replaces (a never stored one is the oldest there is), so the server's answer and any push that came in between are both newer. Null for a setting that is neither stored nor declared: nothing is shown before the server has said.
    private static ResponseSetting? GuessOf(string key, JsonElement value, ResponseSetting? previous)
    {
        SettingValueTypeEnum? valueType = previous?.ValueType ?? SettingCatalog.Find(key)?.ValueType;
        if (valueType is null) return null;

        return new() { Key = key, ValueType = valueType.Value, Value = value.Clone(), TimeModified = previous?.TimeModified ?? DateTime.MinValue };
    }

    // Only while the guess is still what is held: a push that arrived meanwhile is newer than the guess and stays.
    private async Task Undo(ResponseSetting guess, ResponseSetting? previous)
    {
        ResponseSetting? current = await _settingList.Find(guess.Key);
        if (current is null || current.TimeModified != guess.TimeModified) return;

        if (previous is null)
        {
            await _settingList.ApplyDeleted(guess.Key);
        }
        else
        {
            await _settingList.ApplyLocal(previous);
        }
    }

    public async Task ApplySettingUpdated(ResponseSetting setting)
    {
        await _settingList.ApplyUpdated(setting);
    }

    // A stored name that is not a member of the enum (a newer server) counts as no value.
    private async Task<TEnum> GetEnum<TEnum>(string key, object defaultValue) where TEnum : struct, Enum
    {
        ResponseSetting? setting = await _settingList.Find(key);
        try
        {
            if (setting is not null && Enum.TryParse(setting.GetEnumName(), out TEnum stored) && Enum.IsDefined(stored)) return stored;
        }
        catch (InvalidOperationException)
        {
            // Not a name at all: the default below.
        }

        return Enum.Parse<TEnum>((string)defaultValue);
    }

    private void RaiseChanged()
    {
        Changed?.Invoke();
    }
}
