using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ParameterRuleTest
{
    private static List<string> InEverySource(Func<string, List<string>> find)
    {
        return ParameterFileFixture.SourcePathList().SelectMany(path => find(File.ReadAllText(path)).Select(violation => $"{Path.GetFileName(path)} {violation}")).ToList();
    }

    #region -- The convention holds for the components --

    [Fact]
    public void NoOptionalParameter_IsANonNullableValueType()
    {
        Assert.Empty(InEverySource(ParameterFileFixture.OptionalValueTypeList));
    }

    [Fact]
    public void NoOptionalParameter_IsACollectionWithAnInitializer()
    {
        Assert.Empty(InEverySource(ParameterFileFixture.OptionalCollectionList));
    }

    [Fact]
    public void NoParameter_UsesTheRequiredKeyword()
    {
        Assert.Empty(InEverySource(ParameterFileFixture.RequiredKeywordList));
    }

    [Fact]
    public void TheSourceFilesExist_SoTheRulesAboveAreNotAskingNothing()
    {
        Assert.NotEmpty(ParameterFileFixture.SourcePathList());
    }

    #endregion

    #region -- The scanners --

    [Fact]
    public void TheValueTypeScanner_FindsAnOptionalNonNullableValueType()
    {
        Assert.Equal(["Disabled"], ParameterFileFixture.OptionalValueTypeList("[Parameter] public bool Disabled { get; set; }"));
        Assert.Equal(["Disabled"], ParameterFileFixture.OptionalValueTypeList("[Parameter]\n    public bool Disabled { get; set; } = true;"));
        Assert.Equal(["Side"], ParameterFileFixture.OptionalValueTypeList("[Parameter] public PlacementSideEnum Side { get; set; }"));
    }

    [Fact]
    public void TheValueTypeScanner_SkipsTheExceptions()
    {
        Assert.Empty(ParameterFileFixture.OptionalValueTypeList("[Parameter] public bool? Disabled { get; set; }"));
        Assert.Empty(ParameterFileFixture.OptionalValueTypeList("[Parameter] public required bool Disabled { get; set; }"));
        Assert.Empty(ParameterFileFixture.OptionalValueTypeList("[Parameter, EditorRequired] public bool Disabled { get; set; }"));
        Assert.Empty(ParameterFileFixture.OptionalValueTypeList("[Parameter] public bool Open { get; set; }\n[Parameter] public EventCallback<bool> OpenChanged { get; set; }"));
        Assert.Empty(ParameterFileFixture.OptionalValueTypeList("[CascadingParameter] public bool Disabled { get; set; }"));
        Assert.Empty(ParameterFileFixture.OptionalValueTypeList("@page \"/album/{Id:guid}\"\n[Parameter] public Guid Id { get; set; }"));
    }

    [Fact]
    public void TheRequiredKeywordScanner_FindsAParameterAndSkipsAPlainProperty()
    {
        Assert.Equal(["Text"], ParameterFileFixture.RequiredKeywordList("[Parameter, EditorRequired] public required string Text { get; set; }"));
        Assert.Equal(["Context"], ParameterFileFixture.RequiredKeywordList("[CascadingParameter, EditorRequired]\n    public required WizardContext Context { get; set; }"));
        Assert.Empty(ParameterFileFixture.RequiredKeywordList("[Parameter, EditorRequired] public string Text { get; set; }"));
        Assert.Empty(ParameterFileFixture.RequiredKeywordList("public required Guid UserID { get; init; }"));
    }

    [Fact]
    public void TheCollectionScanner_FindsAnInitializer()
    {
        Assert.Equal(["X"], ParameterFileFixture.OptionalCollectionList("[Parameter] public List<Guid> X { get; set; } = [];"));
        Assert.Equal(["X"], ParameterFileFixture.OptionalCollectionList("[Parameter]\n    public IReadOnlySet<Guid> X { get; set; } = new HashSet<Guid>();"));
        Assert.Equal(["X"], ParameterFileFixture.OptionalCollectionList("[Parameter] public Dictionary<Guid, FileSyncStateEnum> X { get; set; } = [];"));
    }

    [Fact]
    public void TheCollectionScanner_SkipsTheFieldPatternAndTheExceptions()
    {
        Assert.Empty(ParameterFileFixture.OptionalCollectionList("[Parameter, AllowNull] public List<Guid> X { get => field ??= []; set; }"));
        Assert.Empty(ParameterFileFixture.OptionalCollectionList("[Parameter] public required List<Guid> X { get; set; }"));
        Assert.Empty(ParameterFileFixture.OptionalCollectionList("[Parameter] public IReadOnlyList<string>? X { get; set; }"));
    }

    #endregion
}
