using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class IsccFinderTest
{
    private static DeploySettings Settings(string iscc = "") => DeploySettings.Default with { IsccPath = iscc };

    [Fact]
    public void Find_TheSetting_WinsWhenItExists() =>
        Assert.Equal(@"C:\Tools\ISCC.exe", IsccFinder.Find(Settings(@"C:\Tools\ISCC.exe"), _ => true, @"C:\OnPath\ISCC.exe"));

    [Fact]
    public void Find_TheSettingPointsAtNothing_FallsBackToPath() =>
        Assert.Equal(@"C:\OnPath\ISCC.exe", IsccFinder.Find(Settings(@"C:\Gone\ISCC.exe"), path => path == @"C:\OnPath\ISCC.exe", @"C:\OnPath\ISCC.exe"));

    [Fact]
    public void Find_NoSetting_UsesPath() =>
        Assert.Equal(@"C:\OnPath\ISCC.exe", IsccFinder.Find(Settings(), _ => true, @"C:\OnPath\ISCC.exe"));

    [Fact]
    public void Find_NothingElse_LooksInTheInnoSetupFolders()
    {
        string? found = IsccFinder.Find(Settings(), path => path.EndsWith(@"Inno Setup 6\ISCC.exe", StringComparison.Ordinal), null);

        Assert.NotNull(found);
        Assert.EndsWith(@"Inno Setup 6\ISCC.exe", found);
    }

    [Fact]
    public void Find_Nowhere_IsNull() => Assert.Null(IsccFinder.Find(Settings(), _ => false, null));

    [Fact]
    public void OnPath_FindsTheFirstFolderWithTheFile()
    {
        string? found = IsccFinder.OnPath(@"C:\A;C:\B;C:\C", path => path == Path.Combine(@"C:\B", "ISCC.exe") || path == Path.Combine(@"C:\C", "ISCC.exe"));

        Assert.Equal(Path.Combine(@"C:\B", "ISCC.exe"), found);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void OnPath_NoPathVariable_IsNull(string? variable) => Assert.Null(IsccFinder.OnPath(variable, _ => true));
}
