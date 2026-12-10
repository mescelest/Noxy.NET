using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Storage;

namespace Noxy.NET.Test.PoE2ItemFilter;

public sealed class SettingsStoreTest : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("magpie-settings-").FullName;

    private string PathFile => Path.Combine(_folder, "data", "settings.json");

    private SettingsStore Store => new(PathFile, "C:\\Default");

    public void Dispose() => Directory.Delete(_folder, true);

    [Fact]
    public void WithoutAFile_GivesTheDefaults_AndWritesNothing()
    {
        Assert.Equal(new AppSettings { FolderGame = "C:\\Default" }, Store.Read());
        Assert.False(File.Exists(PathFile));
    }

    [Fact]
    public async Task WhatIsWritten_IsReadAgain()
    {
        AppSettings settings = new() { FolderGame = "D:\\Game", FolderExportOwn = "E:\\Exports" };

        await Store.Write(settings);

        Assert.Equal(settings, Store.Read());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    public void AFileThatCannotBeRead_GivesTheDefaults_AndIsLeftAsItIs(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathFile)!);
        File.WriteAllText(PathFile, content);

        Assert.Equal("C:\\Default", Store.Read().FolderGame);
        Assert.Equal(content, File.ReadAllText(PathFile));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{ \"Name\": \"MyFilter\", \"GroupList\": [] }")]
    public void TextThatIsNotSettings_IsNull(string content)
    {
        Assert.Null(Store.Deserialize(content));
    }

    [Fact]
    public void FolderExists_AsksTheDisk()
    {
        Assert.True(Store.FolderExists(_folder));
        Assert.False(Store.FolderExists(Path.Combine(_folder, "missing")));
    }
}
