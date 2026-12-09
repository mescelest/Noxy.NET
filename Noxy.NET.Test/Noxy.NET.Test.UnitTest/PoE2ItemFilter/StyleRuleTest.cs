using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The style rules of the repository (variables, no literals) for the Magpie host. The scanners are the media player's; they are tested there.
public class StyleRuleTest
{
    private const string App = "Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp";

    // Hooks a shared component reads with a fallback and a form may set; Magpie sets none of them.
    private static readonly string[] OptionalHookList = ["--input-flex"];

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
    public void TheStylesheetsExist_SoTheRulesAreNotAskingNothing()
    {
        Assert.NotEmpty(StyleFileFixture.ComponentStylePathList(App));
        Assert.True(File.Exists(StyleFileFixture.AppStylePath("variables.css", App)));
        Assert.True(File.Exists(StyleFileFixture.AppStylePath("breakpoints.css", App)));
    }

    [Fact]
    public void BreakpointsCss_SetsTheTwoFlagsTheShellWatches()
    {
        string css = File.ReadAllText(StyleFileFixture.AppStylePath("breakpoints.css", App));

        Assert.Contains("--layout-narrow: 1", css);
        Assert.Contains("--layout-medium: 1", css);
    }

    [Fact]
    public void VariablesCss_DefinesEveryVariableTheUiLibrariesAndTheAppRead()
    {
        // A component may declare a custom property for itself in its own style: that is a definition too.
        List<string> stylePathList = [StyleFileFixture.AppStylePath("variables.css", App), .. StyleFileFixture.UiStylePathList(), .. StyleFileFixture.ComponentStylePathList(App)];
        List<string> definedList = stylePathList.SelectMany(path => StyleFileFixture.VariableDefinitionList(File.ReadAllText(path))).Distinct().ToList();
        List<string> readList = stylePathList.SelectMany(path => StyleFileFixture.VariableReadList(File.ReadAllText(path))).Distinct().ToList();

        Assert.Empty(readList.Where(x => !definedList.Contains(x) && !OptionalHookList.Contains(x)).Order());
    }
}
