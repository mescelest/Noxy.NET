namespace Noxy.NET.Test.MediaPlayer.Fixtures;

// The rule tests read the shared UI libraries by folder name. A folder that was renamed leaves them reading nothing and passing, so these fail first.
public class SharedUiFolderTest
{
    private static readonly string Separator = Path.DirectorySeparatorChar.ToString();

    [Fact]
    public void SourcePathList_FindsSharedUiAndMediaPlayerSources()
    {
        List<string> pathList = ParameterFileFixture.SourcePathList();

        Assert.Contains(pathList, x => x.Contains($"{Separator}Noxy.NET.Shared.UI{Separator}"));
        Assert.Contains(pathList, x => x.Contains($"{Separator}Noxy.NET.Shared.UI.Fluxor{Separator}"));
        Assert.Contains(pathList, x => x.Contains($"{Separator}Noxy.NET.MediaPlayer{Separator}"));
    }

    [Fact]
    public void UiStylePathList_FindsTheSharedUiStyles()
    {
        List<string> pathList = StyleFileFixture.UiStylePathList();

        Assert.NotEmpty(pathList);
        Assert.Contains(pathList, x => x.EndsWith($"{Separator}variables.css", StringComparison.Ordinal));
    }
}
