using System.Security.Cryptography;
using System.Text;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Declarations;

public static class SettingCatalog
{
    public static readonly SettingDeclarationEnumOf<ShuffleModeEnum> Shuffle = new(SettingKey.Shuffle, ShuffleModeEnum.Off);
    public static readonly SettingDeclarationEnumOf<RepeatModeEnum> Repeat = new(SettingKey.Repeat, RepeatModeEnum.No);
    public static readonly SettingDeclarationBoolean MergeOnRename = new(SettingKey.MergeOnRename, false);
    public static readonly SettingDeclarationBoolean KeepQueuedItems = new(SettingKey.KeepQueuedItems, false);

    // How many queue entries after the current one have their files downloaded ahead of time; 0 turns it off.
    public static readonly SettingDeclarationInteger PrefetchCount = new(SettingKey.PrefetchCount, 3, 0, 10);

    // Whether a device writes the current metadata into the files it holds when the metadata changes, and at start.
    public static readonly SettingDeclarationBoolean UpdateFileMetadata = new(SettingKey.UpdateFileMetadata, false);

    // The volume, in percent, the player goes back to when it is unmuted and there is no earlier volume to return to.
    public static readonly SettingDeclarationInteger UnmuteVolume = new(SettingKey.UnmuteVolume, 50, 1, 100);

    // How far the volume moves, in percent, for one notch of the mouse wheel over the volume of the player bar.
    public static readonly SettingDeclarationInteger VolumeWheelStep = new(SettingKey.VolumeWheelStep, 5, 1, 25);

    // Whether the volume of each song is evened out with the loudness measured when it was uploaded.
    public static readonly SettingDeclarationBoolean NormalizeVolume = new(SettingKey.NormalizeVolume, true);

    // The loudness, in LUFS, that normalized songs are brought to.
    public static readonly SettingDeclarationInteger LoudnessTarget = new(SettingKey.LoudnessTarget, -18, -23, -10);

    // How long, in seconds, one song fades into the next when it ends by itself; 0 plays them back to back without a gap.
    public static readonly SettingDeclarationInteger CrossfadeSeconds = new(SettingKey.CrossfadeSeconds, 0, 0, 12);

    public static readonly IReadOnlyList<SettingDeclaration> DeclarationList = [Shuffle, Repeat, MergeOnRename, KeepQueuedItems, PrefetchCount, UpdateFileMetadata, UnmuteVolume, VolumeWheelStep, NormalizeVolume, LoudnessTarget, CrossfadeSeconds];

    // Stands for the declarations themselves in the ETag of the setting list. A setting that is declared, removed or changed (its key or its kind) gives a new one, so every device that holds the list from before asks for it again, though no saved value changed.
    public static readonly Guid Fingerprint = new(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', DeclarationList.Select(x => $"{x.Key}:{x.ValueType}"))))[..16]);

    // The key is exact: "shuffle" is not "Shuffle".
    public static SettingDeclaration? Find(string key)
    {
        return DeclarationList.FirstOrDefault(x => x.Key == key);
    }
}
