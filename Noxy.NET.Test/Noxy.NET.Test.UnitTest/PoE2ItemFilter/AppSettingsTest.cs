using Noxy.NET.PoE2ItemFilter.Application.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class AppSettingsTest
{
    private static readonly string Game = Path.Combine("C:", "Games", "PoE2");
    private static readonly string Other = Path.Combine("D:", "Other");

    private static AppSettings Settings => new() { FolderGame = Game };

    [Fact]
    public void ExportFolder_FollowsTheGameFolder_UntilOneIsChosen()
    {
        Assert.Equal(Path.Combine(Game, "Magpie"), Settings.FolderExport);
        Assert.Equal(Path.Combine(Other, "Magpie"), (Settings with { FolderGame = Other }).FolderExport);
        Assert.Equal(Other, Settings.WithFolderExport(Other).FolderExport);
        Assert.Equal(Other, (Settings.WithFolderExport(Other) with { FolderGame = "E:" }).FolderExport);
    }

    // Choosing the folder it would use anyway is not a choice of its own: it keeps following.
    [Fact]
    public void ChoosingTheDefaultExportFolder_KeepsFollowingTheGameFolder()
    {
        AppSettings settings = Settings.WithFolderExport(Other).WithFolderExport(Path.Combine(Game, "Magpie"));

        Assert.Null(settings.FolderExportOwn);
    }

    [Fact]
    public void Import_TakesTheFoldersThatExistHere()
    {
        AppSettings imported = new() { FolderGame = Other, FolderExportOwn = "E:", IsExportingOnSave = true };

        AppSettingsImport result = Settings.Import(imported, _ => true);

        Assert.Equal(imported, result.Settings);
        Assert.Empty(result.SkippedList);
    }

    [Fact]
    public void Import_LeavesAFolderThatDoesNotExistHere_AndSaysWhich()
    {
        AppSettings imported = new() { FolderGame = Other, FolderExportOwn = "E:" };

        AppSettingsImport result = Settings.Import(imported, folder => folder == "E:");

        Assert.Equal(Game, result.Settings.FolderGame);
        Assert.Equal("E:", result.Settings.FolderExport);
        Assert.Equal(["Path of Exile 2 folder"], result.SkippedList);
    }

    [Fact]
    public void Import_WithoutAnExportFolderOfItsOwn_KeepsTheOneChosenHere()
    {
        AppSettingsImport result = Settings.WithFolderExport("E:").Import(new() { FolderGame = Other }, _ => true);

        Assert.Equal(Other, result.Settings.FolderGame);
        Assert.Equal("E:", result.Settings.FolderExport);
    }
}
