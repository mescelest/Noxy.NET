using System.Text.Json;
using System.Text.Json.Nodes;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Files users already have must keep loading the same. The resources were written by the app as it was before the library, and hold every kind of rule.
// Saved JSON is compared by content: which instances happen to be shared ($id and $ref) does not change what a file says.
public class FilterFileCompatibilityTest : IDisposable
{
    private const string UpdateVariable = "UPDATE_GOLDEN";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "poe2itemfilter-compat-" + Guid.NewGuid().ToString("N"));
    private readonly FilterStore _store;

    public FilterFileCompatibilityTest()
    {
        _store = new(_folder, new FakeBaseTypeCatalog(Game));
    }

    // Only the folder this test made for itself.
    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    #region -- Tests --

    // Files that users have: through the legacy reader and the library, the text is the golden file of before the library.
    [Fact]
    public void Legacy_Filter_Compiles_AsBefore()
    {
        LibraryExport export = _store.ReadFilterFile(ResourceText("FilterEveryRule"))!;
        Library library = new Library().Merge(export);

        FilterCompileResult result = new FilterCompilerService().Compile(library, export.Filter!.ID);

        Assert.Empty(result.ErrorList);
        AssertGolden("FilterEveryRule.filter", result.Text);
    }

    [Fact]
    public void Legacy_Group_Loads_WithEveryRuleAndItsColors()
    {
        LibraryExport export = _store.ReadFilterFile(ResourceText("GroupEveryRule"))!;

        Assert.Single(export.GroupList);
        Assert.NotEmpty(export.BlockList.SelectMany(b => b.RuleList));
        Assert.NotEmpty(export.ColorList);
        Assert.DoesNotContain(export.BlockList.SelectMany(b => b.RuleList), r => r is FilterRule<FilterColor?>);
    }

    [Fact]
    public void Legacy_Block_Loads_WithEveryRule()
    {
        LibraryExport export = _store.ReadFilterFile(ResourceText("BlockEveryRule"))!;

        Assert.Equal(Enum.GetValues<FilterKeywordEnum>().Length, Assert.Single(export.BlockList).RuleList.Count);
    }

    // What the app writes for a filter that came from an old file.
    [Fact]
    public void Export_OfALegacyFilter_IsSavedAsBefore()
    {
        LibraryExport export = _store.ReadFilterFile(ResourceText("FilterEveryRule"))!;

        AssertGolden("FilterEveryRule.export.canonical.json", Canonical(_store.SerializeExport(export)));
    }

    [Fact]
    public async Task RecoveryCopy_OfTheOldKind_LoadsAsBefore()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(Path.Combine(_folder, "recovery.json"), $$"""{"$id":"900","Filter":{{ResourceText("FilterEveryRule")}},"SavedAt":"2026-12-09T10:00:00+00:00"}""", TestContext.Current.CancellationToken);

        RecoveryCopy? copy = await _store.ReadRecovery();

        Assert.NotNull(copy);
        AssertGolden("FilterEveryRule.filter", new FilterCompilerService().Compile(copy.Library, Assert.Single(copy.Library.FilterList).ID).Text);
    }

    #endregion -- Tests --

    #region -- Sample --

    private static readonly Guid BowID = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OrbID = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RemovedID = new("33333333-3333-3333-3333-333333333333");

    // Fixed IDs: the resource files name their base types by them.
    private static readonly GameData Game = new(
        [
            new GameTerm(BowID, GameTermKindEnum.BaseType, "Warden Bow"),
            new GameTerm(OrbID, GameTermKindEnum.BaseType, "Chaos Orb"),
            new GameTerm(RemovedID, GameTermKindEnum.BaseType, "Old Relic", RemovedInPatch: "0.5")
        ],
        []);

    #endregion -- Sample --

    #region -- Files --

    private static string TestFolder() => Path.Combine(StyleFileFixture.RepositoryRoot(), "Noxy.NET.Test", "Noxy.NET.Test.UnitTest", "PoE2ItemFilter");

    private static bool IsRecording => Environment.GetEnvironmentVariable(UpdateVariable) == "1";

    private static string ResourceText(string name) => File.ReadAllText(Path.Combine(TestFolder(), "Resources", $"{name}.json"));

    private static void AssertGolden(string fileName, string actual)
    {
        string path = Path.Combine(TestFolder(), "Golden", fileName);
        string text = actual.Replace("\r\n", "\n");

        if (IsRecording)
        {
            File.WriteAllText(path, text);
            return;
        }

        Assert.True(File.Exists(path), $"The golden file {path} is missing: run the tests once with {UpdateVariable}=1 on code whose output is right.");
        Assert.Equal(File.ReadAllText(path).Replace("\r\n", "\n"), text);
    }

    // The same JSON with every reference written out in full.
    private static string Canonical(string json)
    {
        JsonNode root = JsonNode.Parse(json)!;
        Dictionary<string, JsonNode> byID = [];
        Collect(root, byID);

        return Expand(root, byID)!.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static void Collect(JsonNode? node, Dictionary<string, JsonNode> byID)
    {
        if (node is JsonObject o)
        {
            if (o.TryGetPropertyValue("$id", out JsonNode? id)) byID[id!.GetValue<string>()] = o;
            foreach ((string _, JsonNode? child) in o) Collect(child, byID);
        }
        else if (node is JsonArray array)
        {
            foreach (JsonNode? child in array) Collect(child, byID);
        }
    }

    private static JsonNode? Expand(JsonNode? node, Dictionary<string, JsonNode> byID)
    {
        if (node is JsonArray array) return new JsonArray([.. array.Select(x => Expand(x, byID))]);
        if (node is not JsonObject o) return node?.DeepClone();
        if (o.TryGetPropertyValue("$ref", out JsonNode? reference)) return Expand(byID[reference!.GetValue<string>()], byID);
        if (o.TryGetPropertyValue("$values", out JsonNode? values)) return Expand(values, byID);

        JsonObject result = [];
        foreach ((string key, JsonNode? child) in o.Where(x => x.Key != "$id")) result[key] = Expand(child, byID);

        return result;
    }

    #endregion -- Files --
}
