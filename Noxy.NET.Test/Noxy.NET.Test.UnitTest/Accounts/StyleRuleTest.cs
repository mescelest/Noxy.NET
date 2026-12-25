using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.Accounts;

public class StyleRuleTest
{
    private const string App = "Noxy.NET.Accounts/Noxy.NET.Accounts.WindowsApp";

    private static List<string> InEveryComponentStyle(Func<string, List<string>> find)
    {
        return StyleFileFixture.ComponentStylePathList(App).SelectMany(path => find(File.ReadAllText(path)).Select(violation => $"{Path.GetFileName(path)} {violation}")).ToList();
    }

    [Fact]
    public void NoComponentStyle_HoldsAColourLiteral() => Assert.Empty(InEveryComponentStyle(StyleFileFixture.ColourLiteralList));

    [Fact]
    public void NoComponentStyle_SetsAFontFamilyLiteral() => Assert.Empty(InEveryComponentStyle(StyleFileFixture.FontLiteralList));

    [Fact]
    public void NoComponentStyle_HoldsADurationLiteral() => Assert.Empty(InEveryComponentStyle(StyleFileFixture.DurationLiteralList));

    [Fact]
    public void NoComponentStyle_HoldsASizeLiteral() => Assert.Empty(InEveryComponentStyle(StyleFileFixture.SizeLiteralList));

    [Fact]
    public void VariablesCss_DefinesEveryVariableTheUiLibrariesAndTheAppRead()
    {
        List<string> stylePathList = [StyleFileFixture.AppStylePath("variables.css", App), .. StyleFileFixture.UiStylePathList(), .. StyleFileFixture.ComponentStylePathList(App)];
        List<string> definedList = stylePathList.SelectMany(path => StyleFileFixture.VariableDefinitionList(File.ReadAllText(path))).Distinct().ToList();
        List<string> readList = stylePathList.SelectMany(path => StyleFileFixture.VariableReadList(File.ReadAllText(path))).Distinct().ToList();

        // --input-flex is a hook a shared component reads with a fallback, set by the forms here.
        Assert.Empty(readList.Where(x => !definedList.Contains(x) && x != "--input-flex").Order());
    }
}
