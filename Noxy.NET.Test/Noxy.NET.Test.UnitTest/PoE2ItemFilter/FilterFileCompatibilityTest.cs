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

// Files users already have must keep loading the same. The resources were written by the app as it was before the models became immutable, and hold every kind of rule.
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

    [Fact]
    public void Filter_LoadsAndCompilesAsBefore()
    {
        Filter filter = Load("FilterEveryRule", () => _store.SerializeFilter(SampleFilter()), _store.DeserializeFilter);

        AssertGolden("FilterEveryRule.filter", new FilterCompilerService().Compile(filter).Text);
    }

    [Fact]
    public void Filter_IsSavedAsBefore()
    {
        Filter filter = Load("FilterEveryRule", () => _store.SerializeFilter(SampleFilter()), _store.DeserializeFilter);

        AssertGolden("FilterEveryRule.canonical.json", Canonical(_store.SerializeFilter(filter)));
    }

    [Fact]
    public void GroupExport_IsSavedAsBefore()
    {
        FilterGroupExport package = Load("GroupEveryRule", () => _store.SerializeGroup(SampleGroupExport()), _store.DeserializeGroup);

        AssertGolden("GroupEveryRule.canonical.json", Canonical(_store.SerializeGroup(package)));
    }

    [Fact]
    public void BlockExport_IsSavedAsBefore()
    {
        FilterBlockExport package = Load("BlockEveryRule", () => _store.SerializeBlock(SampleBlockExport()), _store.DeserializeBlock);

        AssertGolden("BlockEveryRule.canonical.json", Canonical(_store.SerializeBlock(package)));
    }

    [Fact]
    public async Task RecoveryCopy_LoadsAsBefore()
    {
        Filter filter = Load("FilterEveryRule", () => _store.SerializeFilter(SampleFilter()), _store.DeserializeFilter);

        await _store.WriteRecovery(filter);
        RecoveryCopy? copy = await _store.ReadRecovery();

        Assert.NotNull(copy);
        AssertGolden("FilterEveryRule.filter", new FilterCompilerService().Compile(copy.Filter).Text);
    }

    #endregion -- Tests --

    #region -- Sample --

    private static readonly Guid BowID = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OrbID = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RemovedID = new("33333333-3333-3333-3333-333333333333");
    private static readonly Guid UnknownID = new("44444444-4444-4444-4444-444444444444");

    // Fixed IDs: the resource files name their base types by them.
    private static readonly GameData Game = new(
        [
            new GameTerm(BowID, GameTermKindEnum.BaseType, "Warden Bow"),
            new GameTerm(OrbID, GameTermKindEnum.BaseType, "Chaos Orb"),
            new GameTerm(RemovedID, GameTermKindEnum.BaseType, "Old Relic", RemovedInPatch: "0.5")
        ],
        []);

    private static readonly FilterColor TextShared = new() { Name = "Shared text", Red = 1, Green = 2, Blue = 3, Alpha = 4 };
    private static readonly FilterColor TextOther = new() { Name = "Other text", Red = 5, Green = 6, Blue = 7 };
    private static readonly FilterColor BorderFirst = new() { Name = "Border", Red = 8, Green = 9, Blue = 10 };
    private static readonly FilterColor BorderSecond = new() { Name = "Border two", Red = 11, Green = 12, Blue = 13 };
    private static readonly FilterColor BackFirst = new() { Name = "Back", Red = 14, Green = 15, Blue = 16, Alpha = 17 };
    private static readonly FilterColor BackSecond = new() { Name = "Back two", Red = 18, Green = 19, Blue = 20 };

    // Every rule a keyword can make, with a value that is not the one a new rule starts with.
    private static FilterRule NotDefault(FilterKeywordEnum keyword)
    {
        return FilterRule.FromKeyword(keyword) switch
        {
            FilterRule<bool> rule => rule with { Value = false },
            FilterRule<FilterColor?> rule => rule with { Value = ColorOf(keyword) },
            FilterRule<FilterFontSize> rule => rule with { Value = new(40) },
            FilterRule<FilterBeamEffect?> rule => rule with { Value = new(FilterColorNameEnum.Blue, true) },
            FilterRule<FilterMinimapIcon?> rule => rule with { Value = new(FilterColorNameEnum.Green, FilterIconSizeEnum.Large, FilterIconShapeEnum.Star) },
            FilterRule<FilterComparatorRarity?> rule => rule with { Value = new() { Value = FilterRarityTypeEnum.Unique, FilterComparatorType = FilterComparatorTypeEnum.GreaterThan } },
            FilterRule<FilterComparatorInt?> rule => rule with { Value = new() { Value = 5, FilterComparatorType = FilterComparatorTypeEnum.GreaterThanOrEqual } },
            FilterRule<int> rule => rule with { Value = 7 },
            FilterRule<string> rule => rule with { Value = "ding.mp3" },
            { } rule => rule
        };
    }

    private static FilterColor ColorOf(FilterKeywordEnum keyword)
    {
        return keyword switch
        {
            FilterKeywordEnum.SetTextColor => TextShared,
            FilterKeywordEnum.SetBorderColor => BorderFirst,
            FilterKeywordEnum.SetBackgroundColor => BackFirst,
            _ => throw new InvalidOperationException($"{keyword} takes no color.")
        };
    }

    private static FilterBlock EveryRuleBlock() => new()
    {
        Name = "Every rule",
        BaseTypeList = [Game.Get(OrbID), Game.Get(BowID), Game.Get(RemovedID), Game.Get(UnknownID)],
        RuleList = [.. Enum.GetValues<FilterKeywordEnum>().Select(NotDefault)]
    };

    private static FilterGroup SampleGroup() => new()
    {
        Name = "Everything",
        BlockList =
        [
            EveryRuleBlock(),
            new FilterBlock { Name = "Hidden", IsShow = false, RuleList = [new FilterRule<FilterColor?> { Keyword = FilterKeywordEnum.SetTextColor, Value = TextShared }] }
        ]
    };

    // The color types in the order a new filter of the app has them, which is not the order of the enum.
    private static Filter SampleFilter() => new()
    {
        Name = "Sample",
        GroupList =
        [
            SampleGroup(),
            new FilterGroup { Name = string.Empty, BlockList = [new FilterBlock { Name = "Bows", BaseTypeList = [Game.Get(BowID)] }, new FilterBlock { Name = "Empty" }] }
        ],
        CustomColorCollection = new Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>
        {
            [FilterColorTypeEnum.Border] = [BorderFirst, BorderSecond],
            [FilterColorTypeEnum.Text] = [TextShared, TextOther],
            [FilterColorTypeEnum.Background] = [BackFirst, BackSecond]
        }
    };

    private static List<FilterColorExport> SampleColorList() =>
    [
        new(FilterColorTypeEnum.Text, TextShared),
        new(FilterColorTypeEnum.Border, BorderFirst),
        new(FilterColorTypeEnum.Background, BackFirst)
    ];

    private static FilterGroupExport SampleGroupExport() => new(SampleGroup(), SampleColorList());

    private static FilterBlockExport SampleBlockExport() => new(EveryRuleBlock(), SampleColorList());

    #endregion -- Sample --

    #region -- Files --

    private static string TestFolder() => Path.Combine(StyleFileFixture.RepositoryRoot(), "Noxy.NET.Test", "Noxy.NET.Test.UnitTest", "PoE2ItemFilter");

    private static bool IsRecording => Environment.GetEnvironmentVariable(UpdateVariable) == "1";

    // A resource is written from the sample only while it does not exist: what an older app wrote is never written over.
    private static T Load<T>(string name, Func<string> sample, Func<string, T?> read) where T : class
    {
        string path = Path.Combine(TestFolder(), "Resources", $"{name}.json");

        if (IsRecording && !File.Exists(path)) File.WriteAllText(path, sample());

        T? loaded = read(File.ReadAllText(path));
        Assert.NotNull(loaded);

        return loaded;
    }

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
