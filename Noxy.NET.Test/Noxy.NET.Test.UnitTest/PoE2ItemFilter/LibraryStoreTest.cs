using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class LibraryStoreTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "poe2itemfilter-library-" + Guid.NewGuid().ToString("N"));
    private readonly FilterStore _filterStore;
    private readonly LibraryStore _store;

    public LibraryStoreTest()
    {
        FakeBaseTypeCatalog catalog = new(SampleGameData.Seed);
        _filterStore = new(_folder, catalog);
        _store = new(_folder, _filterStore, catalog);
    }

    // Only the folder this test made for itself.
    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private string PathLibrary => Path.Combine(_folder, "library.json");

    private static Library Sample()
    {
        FilterColor red = new() { Name = "Red", Red = 255, Green = 0, Blue = 0 };
        FilterBlock block = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, red.ID);
        LibraryGroup group = new() { Name = "G", BlockIDList = [block.ID] };

        return new Library().WithColor(FilterColorTypeEnum.Text, red).WithBlock(block).WithGroup(group).WithFilter(new() { Name = "F", GroupRefList = [new() { GroupID = group.ID }] });
    }

    [Fact]
    public async Task Write_Then_Read_ReturnsTheSameLibrary()
    {
        Library library = Sample();

        await _store.Write(library);
        Library read = await _store.Read();

        Assert.Equal(library.FilterList.Select(x => x.ID), read.FilterList.Select(x => x.ID));
        Assert.Equal(library.BlockList.Select(x => x.ID), read.BlockList.Select(x => x.ID));
        Assert.Equal(library.GroupList.Select(x => x.BlockIDList), read.GroupList.Select(x => x.BlockIDList));
        Assert.Equal(library.AllColors.Select(x => x.ID), read.AllColors.Select(x => x.ID));
        Assert.Equal(library.BlockList[0].ColorIDOf(FilterKeywordEnum.SetTextColor), read.BlockList[0].ColorIDOf(FilterKeywordEnum.SetTextColor));
    }

    [Fact]
    public async Task Read_NoFile_ReturnsAnEmptyLibrary()
    {
        Library library = await _store.Read();

        Assert.Empty(library.FilterList);
        Assert.Empty(library.BlockList);
        Assert.False(File.Exists(PathLibrary));
    }

    [Theory]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public async Task Read_DamagedFile_ReturnsAnEmptyLibrary_AndKeepsTheFile(string text)
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(PathLibrary, text, TestContext.Current.CancellationToken);

        Library library = await _store.Read();

        Assert.Empty(library.FilterList);
        Assert.False(File.Exists(PathLibrary));
        Assert.Equal(text, await File.ReadAllTextAsync(Path.Combine(_folder, "library.damaged.json"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Read_DamagedFile_TwiceInARow_KeepsBoth()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(PathLibrary, "first", TestContext.Current.CancellationToken);
        await _store.Read();
        await File.WriteAllTextAsync(PathLibrary, "second", TestContext.Current.CancellationToken);
        await _store.Read();

        Assert.Equal("first", await File.ReadAllTextAsync(Path.Combine(_folder, "library.damaged.json"), TestContext.Current.CancellationToken));
        Assert.Equal("second", await File.ReadAllTextAsync(Path.Combine(_folder, "library.damaged-2.json"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Write_IsAtomic()
    {
        await _store.Write(Sample());
        string before = await File.ReadAllTextAsync(PathLibrary, TestContext.Current.CancellationToken);

        // A write that dies half way leaves its own temporary file; the library is untouched.
        await File.WriteAllTextAsync(PathLibrary + ".tmp", "half a fi", TestContext.Current.CancellationToken);
        Library read = await _store.Read();

        Assert.Equal(before, await File.ReadAllTextAsync(PathLibrary, TestContext.Current.CancellationToken));
        Assert.Single(read.FilterList);

        await _store.Write(Sample());

        Assert.False(File.Exists(PathLibrary + ".tmp"));
    }

    [Fact]
    public async Task Write_Concurrent_NeverShareTheTemporaryFile()
    {
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _store.Write(Sample())));

        Assert.Single(Directory.GetFiles(_folder));
        Assert.Single((await _store.Read()).FilterList);
    }

    [Fact]
    public async Task FirstRun_WithARecoveryCopy_MigratesItIntoTheLibrary()
    {
        string json = await File.ReadAllTextAsync(Path.Combine(StyleFileFixture.RepositoryRoot(), "Noxy.NET.Test", "Noxy.NET.Test.UnitTest", "PoE2ItemFilter", "Resources", "FilterEveryRule.json"), TestContext.Current.CancellationToken);
        LibraryExport export = _filterStore.ReadFilterFile(json)!;
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(Path.Combine(_folder, "recovery.json"), $$"""{"$id":"900","Filter":{{json}},"SavedAt":"2026-12-09T10:00:00+00:00"}""", TestContext.Current.CancellationToken);

        Library library = await _store.Read();

        Assert.Equal(export.Filter!.ID, Assert.Single(library.FilterList).ID);
        Assert.Equal(new FilterCompilerService().Compile(new Library().Merge(export), export.Filter.ID).Text, new FilterCompilerService().Compile(library, export.Filter.ID).Text);
        Assert.True(File.Exists(PathLibrary));
        Assert.True(File.Exists(Path.Combine(_folder, "recovery.json")));
    }

    [Fact]
    public async Task FirstRun_WithoutAnything_WritesNothing()
    {
        await _store.Read();

        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public async Task Read_LockedFile_Throws_AndLeavesIt()
    {
        await _store.Write(Sample());

        using (new FileStream(PathLibrary, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await Assert.ThrowsAsync<IOException>(() => _store.Read());
        }

        Assert.Single((await _store.Read()).FilterList);
    }
}
