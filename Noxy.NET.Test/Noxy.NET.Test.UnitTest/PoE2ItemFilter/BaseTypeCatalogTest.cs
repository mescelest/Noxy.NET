using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The groups the base-type picker offers, as they were when the constants lived in the Domain project (the sizes were counted from that code before it moved).
public class BaseTypeCatalogTest
{
    private static readonly Dictionary<string, int> ExpectedSizeByGroup = new()
    {
        ["Currency (Basic)"] = 39,
        ["Currency (Abyssal)"] = 12,
        ["Currency (Aldur)"] = 20,
        ["Currency (Vaal)"] = 11,
        ["Catalysts (Basic)"] = 13,
        ["Catalysts (Refined)"] = 13,
        ["Liquid Emotions"] = 26,
        ["Alloys"] = 13,
        ["Essences (Unique)"] = 6,
        ["Essences (Perfect)"] = 19,
        ["Essences (Greater)"] = 19,
        ["Essences (Normal)"] = 19,
        ["Essences (Lesser)"] = 19,
        ["Augments (Aldur)"] = 48,
        ["Augments (Ancient)"] = 8,
        ["Augments (Basic)"] = 60,
        ["Augments (Idols)"] = 35,
        ["Augments (Soul cores)"] = 34,
        ["Augments (Unique)"] = 36,
        ["Omens (Basic)"] = 36,
        ["Omens (Abyssal)"] = 8,
        ["Fragments"] = 39,
        ["Tablets"] = 8,
        ["Wombgifts"] = 5,
        ["Relics"] = 7,
        ["Flasks (Life)"] = 9,
        ["Flasks (Mana)"] = 9,
        ["Skill Gems"] = 3,
        ["Skill Gems (Kalguuran)"] = 49,
        ["Lineage Gems (Base)"] = 21,
        ["Lineage Gems (Abyss)"] = 4,
        ["Lineage Gems (Aldur)"] = 11,
        ["Lineage Gems (Anomaly)"] = 15,
        ["Lineage Gems (Arbiter)"] = 5,
        ["Lineage Gems (Breach)"] = 10,
        ["Lineage Gems (Misc)"] = 6,
        ["Lineage Gems (Temple)"] = 5,
        ["Weapons: One-Hand Maces"] = 20,
        ["Weapons: Two-Hand Maces"] = 20,
        ["Weapons: Staves"] = 9,
        ["Weapons: Quarterstaves"] = 21,
        ["Weapons: Bows"] = 20,
        ["Weapons: Crossbows"] = 22,
        ["Weapons: Wands"] = 7,
        ["Weapons: Sceptres"] = 5,
        ["Weapons: Spears"] = 23,
        ["Weapons: Quivers"] = 11,
        ["Weapons: Talismans"] = 24,
        ["Amulets (Basic)"] = 10,
        ["Amulets (Restricted)"] = 11,
        ["Rings (Basic)"] = 11,
        ["Rings (Restricted)"] = 11,
        ["Belts"] = 15,
        ["Charms"] = 12,
        ["Jewels"] = 8,
        ["Armor: Helmets"] = 14,
        ["Armor: Chests"] = 17,
        ["Armor: Gloves"] = 12,
        ["Armor: Boots"] = 12,
        ["Armor: Shields"] = 18,
        ["Evasion: Helmets"] = 14,
        ["Evasion: Chests"] = 17,
        ["Evasion: Gloves"] = 13,
        ["Evasion: Boots"] = 12,
        ["Evasion: Shields"] = 17,
        ["Energy Shield: Helmets"] = 14,
        ["Energy Shield: Chests"] = 17,
        ["Energy Shield: Gloves"] = 12,
        ["Energy Shield: Boots"] = 12,
        ["Energy Shield: Foci"] = 17,
        ["Armor/Evasion: Helmets"] = 12,
        ["Armor/Evasion: Chests"] = 15,
        ["Armor/Evasion: Gloves"] = 10,
        ["Armor/Evasion: Boots"] = 9,
        ["Armor/Evasion: Shields"] = 16,
        ["Armor/Energy Shield: Helmets"] = 12,
        ["Armor/Energy Shield: Chests"] = 16,
        ["Armor/Energy Shield: Gloves"] = 9,
        ["Armor/Energy Shield: Boots"] = 9,
        ["Armor/Energy Shield: Shields"] = 15,
        ["Evasion/Energy Shield: Helmets"] = 12,
        ["Evasion/Energy Shield: Chests"] = 15,
        ["Evasion/Energy Shield: Gloves"] = 9,
        ["Evasion/Energy Shield: Boots"] = 9,
    };

    [Fact]
    public void BaseTypes_HasTheSameGroupsAndSizesAsBefore()
    {
        Dictionary<string, int> actual = SampleGameData.Seed.CategoryList.ToDictionary(x => x.Name, x => x.TermIDList.Count);

        Assert.Equal(ExpectedSizeByGroup.OrderBy(x => x.Key, StringComparer.Ordinal), actual.OrderBy(x => x.Key, StringComparer.Ordinal));
    }

    [Fact]
    public void BaseTypes_NoGroupHasABlankOrRepeatedName()
    {
        GameData data = SampleGameData.Seed;

        foreach (GameCategory category in data.CategoryList)
        {
            List<string> nameList = [.. category.TermIDList.Select(id => data.Get(id).Name)];
            Assert.False(nameList.Any(string.IsNullOrWhiteSpace), $"{category.Name} has a blank name.");
            Assert.Equal(nameList.Count, nameList.Distinct().Count());
        }
    }
}
