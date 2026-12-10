using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class FilterStoreTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "poe2itemfilter-test-" + Guid.NewGuid().ToString("N"));
    private readonly FilterStore _store;

    public FilterStoreTest()
    {
        _store = new(_folder, new FakeBaseTypeCatalog(SampleGameData.Seed));
    }

    // Only the folder this test made for itself.
    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private static string ResourcePath(string name) => Path.Combine(StyleFileFixture.RepositoryRoot(), "Noxy.NET.Test", "Noxy.NET.Test.UnitTest", "PoE2ItemFilter", "Resources", $"{name}.json");

    private static Filter FilterOf(FilterGroupExport package)
    {
        Filter filter = new() { Name = "Test", GroupList = [package.Group] };
        foreach (FilterColorExport color in package.ColorList) filter.CustomColorCollection[color.Type] = [.. filter.CustomColorCollection[color.Type], color.Color];

        return filter;
    }

    private string RecoveryPath => Path.Combine(_folder, "recovery.json");

    #region -- Files --

    [Theory]
    [InlineData("Uniques")]
    [InlineData("Currency")]
    [InlineData("Essences")]
    [InlineData("LiquidEmotions")]
    public void DeserializeGroup_ReadsTheExampleFile(string name)
    {
        FilterGroupExport? package = _store.DeserializeGroup(File.ReadAllText(ResourcePath(name)));

        Assert.NotNull(package);
        Assert.False(string.IsNullOrWhiteSpace(package.Group.Name));
        Assert.NotEmpty(package.Group.BlockList);
        Assert.NotEmpty(package.ColorList);
    }

    [Theory]
    [InlineData("Uniques")]
    [InlineData("Currency")]
    [InlineData("Essences")]
    [InlineData("LiquidEmotions")]
    public void SerializeFilter_ThenDeserializeFilter_GivesAFilterThatCompilesToTheSameText(string name)
    {
        Filter original = FilterOf(_store.DeserializeGroup(File.ReadAllText(ResourcePath(name)))!);

        Filter? read = _store.DeserializeFilter(_store.SerializeFilter(original));

        Assert.NotNull(read);
        FilterCompilerService compiler = new();
        Assert.Equal(compiler.Compile(original).Text, compiler.Compile(read).Text);
    }

    [Fact]
    public void SerializeGroup_ThenDeserializeGroup_KeepsTheGroupAndItsColours()
    {
        FilterGroupExport original = _store.DeserializeGroup(File.ReadAllText(ResourcePath("Currency")))!;

        FilterGroupExport? read = _store.DeserializeGroup(_store.SerializeGroup(original));

        Assert.NotNull(read);
        Assert.Equal(original.Group.Name, read.Group.Name);
        Assert.Equal(original.Group.BlockList.Count, read.Group.BlockList.Count);
        Assert.Equal(original.ColorList.Count, read.ColorList.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[1, 2]")]
    public void Deserialize_TextThatIsNotAFilterOrAGroup_GivesNull(string text)
    {
        Assert.Null(_store.DeserializeFilter(text));
        Assert.Null(_store.DeserializeGroup(text));
    }

    #endregion -- Files --

    #region -- Recovery copy --

    [Fact]
    public async Task WriteRecovery_ThenReadRecovery_GivesTheFilterAndTheTimeItWasWritten()
    {
        Filter filter = FilterOf(_store.DeserializeGroup(File.ReadAllText(ResourcePath("Uniques")))!);
        DateTimeOffset before = DateTimeOffset.UtcNow.AddSeconds(-1);

        await _store.WriteRecovery(filter);
        RecoveryCopy? copy = await _store.ReadRecovery();

        Assert.NotNull(copy);
        Assert.Equal(new FilterCompilerService().Compile(filter).Text, new FilterCompilerService().Compile(copy.Filter).Text);
        Assert.InRange(copy.SavedAt, before, DateTimeOffset.UtcNow.AddSeconds(1));
    }

    [Fact]
    public async Task ReadRecovery_NoFile_GivesNull()
    {
        Assert.Null(await _store.ReadRecovery());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("{\"Unrelated\": 1}")]
    [InlineData("[1, 2]")]
    [InlineData("{\"SavedAt\": \"2026-12-09T10:00:00+00:00\", \"Filter\": ")]
    public async Task ReadRecovery_FileThatCannotBeRead_GivesNull_AndNeverThrows(string content)
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(RecoveryPath, content);

        Assert.Null(await _store.ReadRecovery());
    }

    [Fact]
    public async Task DeleteRecovery_RemovesTheFile_AndIsFineWhenThereIsNone()
    {
        await _store.DeleteRecovery();
        await _store.WriteRecovery(new() { Name = "Test" });
        Assert.True(File.Exists(RecoveryPath));

        await _store.DeleteRecovery();

        Assert.False(File.Exists(RecoveryPath));
        Assert.Null(await _store.ReadRecovery());
    }

    [Fact]
    public async Task WriteRecovery_ManyAtOnce_NoneFails_AndTheLastToStartIsTheCopy()
    {
        Task[] writeList = [.. Enumerable.Range(0, 30).Select(i => _store.WriteRecovery(new() { Name = $"Filter {i}" }))];

        await Task.WhenAll(writeList);

        Assert.NotNull(await _store.ReadRecovery());
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task WriteRecovery_ReplacesAnEarlierCopy_AndLeavesNoOtherFile()
    {
        await _store.WriteRecovery(new() { Name = "First" });
        await _store.WriteRecovery(new() { Name = "Second" });

        RecoveryCopy? copy = await _store.ReadRecovery();

        Assert.Equal("Second", copy?.Filter.Name);
        Assert.Equal([RecoveryPath], Directory.GetFiles(_folder));
    }

    #endregion -- Recovery copy --

    // The file holds the ID of a base type and nothing else about it: the name and whether the game still has it come from the game data when it is read.
    [Fact]
    public void BaseTypes_AreWrittenAsTheirIdsOnly_AndReadBackAsTheModels()
    {
        BaseType orb = SampleGameData.SeedBaseType("Divine Orb");
        FilterBlock block = FilterBlock.Default with { BaseTypeList = [orb] };
        FilterGroupExport package = new(FilterGroup.Default with { BlockList = [block] }, []);

        string json = _store.SerializeGroup(package);
        FilterGroupExport read = _store.DeserializeGroup(json)!;

        Assert.Contains($"\"{orb.ID}\"", json);
        Assert.DoesNotContain("Divine Orb", json);
        Assert.Same(orb, Assert.Single(read.Group.BlockList[0].BaseTypeList));
    }

    [Fact]
    public void ABaseTypeTheGameDataDoesNotKnow_IsKeptAndWrittenBackAsItWas()
    {
        Guid id = Guid.NewGuid();
        FilterBlock block = FilterBlock.Default with { BaseTypeList = [SampleGameData.Seed.Get(id)] };

        FilterGroupExport read = _store.DeserializeGroup(_store.SerializeGroup(new(FilterGroup.Default with { BlockList = [block] }, [])))!;

        BaseType unknown = Assert.Single(read.Group.BlockList[0].BaseTypeList);
        Assert.Equal(id, unknown.ID);
        Assert.True(unknown.IsOutdated);
    }

    [Fact]
    public async Task WriteCompiled_ReplacesTheFileOfThatName()
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, "MyFilter.filter");
        File.WriteAllText(path, "an older and much longer filter");

        Assert.True(await _store.WriteCompiled(_folder, "MyFilter", "Show"));

        Assert.Equal("Show"u8.ToArray(), File.ReadAllBytes(path)); // no byte order mark
    }

    // A missing game folder means the setting is wrong, so it is not made.
    [Fact]
    public async Task WriteCompiled_WithoutTheFolder_WritesNothing()
    {
        string missing = Path.Combine(_folder, "missing");

        Assert.False(await _store.WriteCompiled(missing, "MyFilter", "Show"));
        Assert.False(Directory.Exists(missing));
    }

    [Fact]
    public async Task WriteExport_WritesTheJsonUnderTheName_MakingTheExportFolder()
    {
        Directory.CreateDirectory(_folder);
        string folder = Path.Combine(_folder, "Magpie");

        await _store.WriteExport(folder, "MyFilter", "{}");

        Assert.Equal("{}", File.ReadAllText(Path.Combine(folder, "MyFilter.json")));
    }

    [Fact]
    public void PrepareFolder_MakesTheFolder_OnlyInsideOneThatExists()
    {
        Directory.CreateDirectory(_folder);
        string folder = Path.Combine(_folder, "Magpie");
        string orphan = Path.Combine(_folder, "missing", "Magpie");

        _store.PrepareFolder(folder);
        _store.PrepareFolder(orphan);

        Assert.True(Directory.Exists(folder));
        Assert.False(Directory.Exists(Path.GetDirectoryName(orphan)));
    }
}
