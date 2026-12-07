using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.Test.MediaPlayer.Metadata;

public class SettingCatalogTest
{
    [Fact]
    public void TheSettingsAreDeclaredInOrder_WithTheirKeys()
    {
        Assert.Equal(
            [
                SettingKey.Shuffle, SettingKey.Repeat, SettingKey.MergeOnRename, SettingKey.KeepQueuedItems, SettingKey.SessionJoinMode, SettingKey.PrefetchCount, SettingKey.UpdateFileMetadata, SettingKey.UnmuteVolume, SettingKey.VolumeWheelStep,
                SettingKey.NormalizeVolume,
                SettingKey.LoudnessTarget, SettingKey.CrossfadeSeconds, SettingKey.LyricsStepMilliseconds, SettingKey.LyricsFineStepMilliseconds, SettingKey.SongExportPattern, SettingKey.LyricsExportPattern, SettingKey.LyricsTextSize,
                SettingKey.LyricsStampDecimals, SettingKey.SearchDelayMilliseconds, SettingKey.SearchHotkey
            ],
            SettingCatalog.DeclarationList.Select(x => x.Key).ToList());
        Assert.Equal(
            [
                "Shuffle", "Repeat", "MergeOnRename", "KeepQueuedItems", "SessionJoinMode", "PrefetchCount", "UpdateFileMetadata", "UnmuteVolume", "VolumeWheelStep", "NormalizeVolume", "LoudnessTarget", "CrossfadeSeconds", "LyricsStepMilliseconds",
                "LyricsFineStepMilliseconds",
                "SongExportPattern", "LyricsExportPattern", "LyricsTextSize", "LyricsStampDecimals", "SearchDelayMilliseconds", "SearchHotkey"
            ],
            SettingCatalog.DeclarationList.Select(x => x.Key).ToList());
    }

    [Fact]
    public void TheLyricsAndExportSettings_HaveTheirTypesDefaultsAndRanges()
    {
        Assert.Equal(SettingValueTypeEnum.Integer, SettingCatalog.LyricsStepMilliseconds.ValueType);
        Assert.Equal((1000, 10, 10000), (SettingCatalog.LyricsStepMilliseconds.Default, SettingCatalog.LyricsStepMilliseconds.Minimum, SettingCatalog.LyricsStepMilliseconds.Maximum));
        Assert.Equal(SettingValueTypeEnum.Integer, SettingCatalog.LyricsFineStepMilliseconds.ValueType);
        Assert.Equal((100, 10, 1000), (SettingCatalog.LyricsFineStepMilliseconds.Default, SettingCatalog.LyricsFineStepMilliseconds.Minimum, SettingCatalog.LyricsFineStepMilliseconds.Maximum));
        Assert.Equal(SettingValueTypeEnum.Integer, SettingCatalog.LyricsStampDecimals.ValueType);
        Assert.Equal((1, 0, 2), (SettingCatalog.LyricsStampDecimals.Default, SettingCatalog.LyricsStampDecimals.Minimum, SettingCatalog.LyricsStampDecimals.Maximum));
        Assert.Equal(SettingValueTypeEnum.Text, SettingCatalog.SongExportPattern.ValueType);
        Assert.Equal("{title}", SettingCatalog.SongExportPattern.DefaultValue);
        Assert.Equal(SettingValueTypeEnum.Text, SettingCatalog.LyricsExportPattern.ValueType);
        Assert.Equal("{artist} - {title}", SettingCatalog.LyricsExportPattern.DefaultValue);
        Assert.Equal(200, SettingCatalog.SongExportPattern.MaxLength);
        Assert.Equal(200, SettingCatalog.LyricsExportPattern.MaxLength);
        Assert.Same(SettingCatalog.SongExportPattern, SettingCatalog.Find("SongExportPattern"));
    }

    [Fact]
    public void SettingCatalog_SearchDelay_DefaultIs300InRange0To2000()
    {
        Assert.Equal(SettingValueTypeEnum.Integer, SettingCatalog.SearchDelayMilliseconds.ValueType);
        Assert.Equal((300, 0, 2000), (SettingCatalog.SearchDelayMilliseconds.Default, SettingCatalog.SearchDelayMilliseconds.Minimum, SettingCatalog.SearchDelayMilliseconds.Maximum));
    }

    [Fact]
    public void SettingCatalog_SearchHotkey_IsTextDefaultCtrlKeyK()
    {
        Assert.Equal(SettingValueTypeEnum.Text, SettingCatalog.SearchHotkey.ValueType);
        Assert.Equal("Ctrl+KeyK", SettingCatalog.SearchHotkey.DefaultValue);
        Assert.Equal(SettingCatalog.SearchHotkeyDefault, SettingCatalog.SearchHotkey.DefaultValue);
        Assert.Equal(40, SettingCatalog.SearchHotkey.MaxLength);
    }

    [Fact]
    public void PrefetchCount_IsAnIntegerFromZeroToTen_DefaultThree()
    {
        Assert.Equal(SettingValueTypeEnum.Integer, SettingCatalog.PrefetchCount.ValueType);
        Assert.Equal((3, 0, 10), (SettingCatalog.PrefetchCount.Default, SettingCatalog.PrefetchCount.Minimum, SettingCatalog.PrefetchCount.Maximum));
        Assert.Equal(7, SettingCatalog.PrefetchCount.ParseValue(JsonSerializer.SerializeToElement(7)));
        Assert.ThrowsAny<Exception>(() => SettingCatalog.PrefetchCount.ParseValue(JsonSerializer.SerializeToElement(11)));
        Assert.ThrowsAny<Exception>(() => SettingCatalog.PrefetchCount.ParseValue(JsonSerializer.SerializeToElement(-1)));
    }

    [Fact]
    public void UnmuteVolume_IsAnIntegerFromOneToOneHundred_DefaultFifty()
    {
        Assert.Equal(SettingValueTypeEnum.Integer, SettingCatalog.UnmuteVolume.ValueType);
        Assert.Equal((50, 1, 100), (SettingCatalog.UnmuteVolume.Default, SettingCatalog.UnmuteVolume.Minimum, SettingCatalog.UnmuteVolume.Maximum));
        Assert.Equal(75, SettingCatalog.UnmuteVolume.ParseValue(JsonSerializer.SerializeToElement(75)));
        Assert.ThrowsAny<Exception>(() => SettingCatalog.UnmuteVolume.ParseValue(JsonSerializer.SerializeToElement(0)));
        Assert.ThrowsAny<Exception>(() => SettingCatalog.UnmuteVolume.ParseValue(JsonSerializer.SerializeToElement(101)));
    }


    [Fact]
    public void Fingerprint_IsStable_AndNotEmpty()
    {
        Assert.NotEqual(Guid.Empty, SettingCatalog.Fingerprint);
        Assert.Equal(SettingCatalog.Fingerprint, SettingCatalog.Fingerprint);
    }

    [Fact]
    public void VolumeWheelStep_IsAnIntegerFromOneToTwentyFive_DefaultFive()
    {
        Assert.Equal(SettingValueTypeEnum.Integer, SettingCatalog.VolumeWheelStep.ValueType);
        Assert.Equal((5, 1, 25), (SettingCatalog.VolumeWheelStep.Default, SettingCatalog.VolumeWheelStep.Minimum, SettingCatalog.VolumeWheelStep.Maximum));
        Assert.Equal(10, SettingCatalog.VolumeWheelStep.ParseValue(JsonSerializer.SerializeToElement(10)));
        Assert.ThrowsAny<Exception>(() => SettingCatalog.VolumeWheelStep.ParseValue(JsonSerializer.SerializeToElement(0)));
        Assert.ThrowsAny<Exception>(() => SettingCatalog.VolumeWheelStep.ParseValue(JsonSerializer.SerializeToElement(26)));
    }

    [Fact]
    public void TheKeysAreUnique()
    {
        Assert.Equal(SettingCatalog.DeclarationList.Count, SettingCatalog.DeclarationList.Select(x => x.Key).Distinct().Count());
    }

    [Fact]
    public void EveryDefault_IsAcceptedByItsOwnDeclaration()
    {
        foreach (SettingDeclaration declaration in SettingCatalog.DeclarationList)
        {
            JsonElement element = JsonSerializer.SerializeToElement(declaration.DefaultValue);

            Assert.Equal(declaration.DefaultValue, declaration.ParseValue(element));
        }
    }

    [Fact]
    public void TheDeclaredTypesAndDefaults_AreTheOnesOfTheDesign()
    {
        Assert.Equal(SettingValueTypeEnum.Enum, SettingCatalog.Shuffle.ValueType);
        Assert.Equal(nameof(ShuffleModeEnum.Off), SettingCatalog.Shuffle.DefaultValue);
        Assert.Equal([nameof(ShuffleModeEnum.Off), nameof(ShuffleModeEnum.Random), nameof(ShuffleModeEnum.SpreadArtists)], SettingCatalog.Shuffle.MemberNameList);
        Assert.Equal(SettingValueTypeEnum.Enum, SettingCatalog.Repeat.ValueType);
        Assert.Equal(nameof(RepeatModeEnum.No), SettingCatalog.Repeat.DefaultValue);
        Assert.Equal([nameof(RepeatModeEnum.No), nameof(RepeatModeEnum.Once), nameof(RepeatModeEnum.Forever)], SettingCatalog.Repeat.MemberNameList);
        Assert.Equal(SettingValueTypeEnum.Boolean, SettingCatalog.MergeOnRename.ValueType);
        Assert.Equal(false, SettingCatalog.MergeOnRename.DefaultValue);
    }

    [Fact]
    public void Catalog_ContainsKeepQueuedItems_DefaultFalse()
    {
        Assert.Contains(SettingCatalog.KeepQueuedItems, SettingCatalog.DeclarationList);
        Assert.Equal(SettingValueTypeEnum.Boolean, SettingCatalog.KeepQueuedItems.ValueType);
        Assert.Equal(false, SettingCatalog.KeepQueuedItems.DefaultValue);
        Assert.Equal("KeepQueuedItems", SettingKey.KeepQueuedItems);
    }


    [Fact]
    public void Catalog_ContainsUpdateFileMetadata_DefaultTrue()
    {
        Assert.Contains(SettingCatalog.UpdateFileMetadata, SettingCatalog.DeclarationList);
        Assert.Equal(SettingValueTypeEnum.Boolean, SettingCatalog.UpdateFileMetadata.ValueType);
        Assert.Equal(true, SettingCatalog.UpdateFileMetadata.DefaultValue);
        Assert.Equal("UpdateFileMetadata", SettingKey.UpdateFileMetadata);
    }

    [Fact]
    public void Find_IsCaseExact_ForKeepQueuedItems()
    {
        Assert.Same(SettingCatalog.KeepQueuedItems, SettingCatalog.Find("KeepQueuedItems"));
        Assert.Null(SettingCatalog.Find("keepQueuedItems"));
        Assert.Null(SettingCatalog.Find("KEEPQUEUEDITEMS"));
    }

    [Fact]
    public void Find_ReturnsTheDeclarationOfAKey_AndIsCaseSensitive()
    {
        Assert.Same(SettingCatalog.Shuffle, SettingCatalog.Find("Shuffle"));
        Assert.Same(SettingCatalog.MergeOnRename, SettingCatalog.Find(SettingKey.MergeOnRename));
        Assert.Null(SettingCatalog.Find("shuffle"));
        Assert.Null(SettingCatalog.Find("Volume"));
        Assert.Null(SettingCatalog.Find("Nope"));
        Assert.Null(SettingCatalog.Find(string.Empty));
    }

    [Fact]
    public void Catalog_ContainsTheVolumeNormalizationAndCrossfadeSettings()
    {
        Assert.Contains(SettingCatalog.NormalizeVolume, SettingCatalog.DeclarationList);
        Assert.Contains(SettingCatalog.LoudnessTarget, SettingCatalog.DeclarationList);
        Assert.Contains(SettingCatalog.CrossfadeSeconds, SettingCatalog.DeclarationList);
        Assert.Equal(true, SettingCatalog.NormalizeVolume.DefaultValue);
        Assert.Equal(-18, SettingCatalog.LoudnessTarget.DefaultValue);
        Assert.Equal(0, SettingCatalog.CrossfadeSeconds.DefaultValue);
        Assert.Same(SettingCatalog.CrossfadeSeconds, SettingCatalog.Find("CrossfadeSeconds"));
        Assert.Equal("NormalizeVolume", SettingKey.NormalizeVolume);
        Assert.Equal("LoudnessTarget", SettingKey.LoudnessTarget);
    }

    [Theory]
    [InlineData(-9)]
    [InlineData(-24)]
    public void LoudnessTarget_RejectsAValueOutsideTheRange(int value)
    {
        Assert.ThrowsAny<Exception>(() => SettingCatalog.LoudnessTarget.ParseValue(JsonSerializer.SerializeToElement(value)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(13)]
    public void CrossfadeSeconds_RejectsAValueOutsideTheRange(int value)
    {
        Assert.ThrowsAny<Exception>(() => SettingCatalog.CrossfadeSeconds.ParseValue(JsonSerializer.SerializeToElement(value)));
    }
}
