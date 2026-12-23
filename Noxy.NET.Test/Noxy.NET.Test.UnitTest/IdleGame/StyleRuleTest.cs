using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.IdleGame;

// The style rules of the repository (variables, no literals) for the game's host. The scanners are the media player's; they are tested there.
public class StyleRuleTest
{
    private const string App = "Noxy.NET.IdleGame/Noxy.NET.IdleGame.WindowsApp";
    private const string Login = "Shared/Noxy.NET.Shared.Client";

    // Hooks a shared component reads with a fallback and a form may set; this app sets none of them.
    private static readonly string[] OptionalHookList = ["--input-flex"];

    private static List<string> InEveryComponentStyle(Func<string, List<string>> find)
    {
        return StyleFileFixture.ComponentStylePathList(App).Concat(StyleFileFixture.ComponentStylePathList(Login)).SelectMany(path => find(File.ReadAllText(path)).Select(violation => $"{Path.GetFileName(path)} {violation}")).ToList();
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
    }

    [Fact]
    public void VariablesCss_DefinesEveryVariableTheUiLibrariesAndTheAppRead()
    {
        List<string> stylePathList = [StyleFileFixture.AppStylePath("variables.css", App), .. StyleFileFixture.UiStylePathList(), .. StyleFileFixture.ComponentStylePathList(App)];
        List<string> definedList = stylePathList.SelectMany(path => StyleFileFixture.VariableDefinitionList(File.ReadAllText(path))).Distinct().ToList();
        List<string> readList = stylePathList.SelectMany(path => StyleFileFixture.VariableReadList(File.ReadAllText(path))).Distinct().ToList();

        Assert.Empty(readList.Where(x => !definedList.Contains(x) && !OptionalHookList.Contains(x)).Order());
    }
}
