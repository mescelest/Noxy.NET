using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Setting;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface ISettingService
{
    // Raised after the local copy changed.
    event Action? Changed;

    // The stored settings, in the order the server sent them.
    Task<List<ResponseSetting>> GetSettingList();

    Task<ShuffleModeEnum> GetShuffle();

    Task<RepeatModeEnum> GetRepeat();

    Task<bool> GetKeepQueuedItems();

    Task<SessionJoinModeEnum> GetSessionJoinMode();

    // Whether this device writes the current metadata into the files it holds by itself. A stored value of the wrong kind counts as no value.
    Task<bool> GetUpdateFileMetadata();

    // How many queue entries ahead of the current one are downloaded in advance. A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetPrefetchCount();

    // The volume, in percent, to unmute to when there is no earlier volume to return to. A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetUnmuteVolume();

    // The percent the volume moves for one notch of the mouse wheel over it. A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetVolumeWheelStep();

    // Whether the volume of each song is evened out by its measured loudness. A stored value of the wrong kind counts as no value.
    Task<bool> GetNormalizeVolume();

    // The loudness, in LUFS, that normalized songs are brought to. A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetLoudnessTarget();

    // The seconds one song fades into the next; 0 is gapless. A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetCrossfadeSeconds();

    // The milliseconds one step of a line time in the lyrics editor moves it, and the same with Shift held. A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetLyricsStepMilliseconds();

    Task<int> GetLyricsFineStepMilliseconds();

    // The size of the lines of the lyrics view in percent. A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetLyricsTextSize();

    // How many decimals of a second a stamped line time keeps (0 to 2). A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetLyricsStampDecimals();

    // How an exported song or set of lyrics is named: {title}, {artist} and {album} are replaced, a slash makes a folder. A stored value of the wrong kind, empty or too long counts as no value.
    Task<string> GetSongExportPattern();

    Task<string> GetLyricsExportPattern();

    // The milliseconds the search waits after the last key (0 to 2000). A stored value of the wrong kind or outside the range counts as no value.
    Task<int> GetSearchDelayMilliseconds();

    // The hotkey that opens the search box, as the text of a KeyCombo. A stored value of the wrong kind, empty or too long counts as no value; whether the text is a usable combo is for the KeyCombo to say.
    Task<string> GetSearchHotkey();

    // Sends the stored ETag unless force is set or the local list is empty. A failed network call changes nothing.
    Task SyncSettingList(bool force = false);

    // Throws when the server cannot be reached (HttpRequestException and the like) or refuses the value (ApiException): nothing is saved then.
    // The server is the authority: only its answer is saved, so a refused or offline write leaves the local value as it was.
    Task Update(string key, JsonElement value);

    // The push handler: never writes an ETag, and an older or equal TimeModified is ignored.
    Task ApplySettingUpdated(ResponseSetting setting);
}
