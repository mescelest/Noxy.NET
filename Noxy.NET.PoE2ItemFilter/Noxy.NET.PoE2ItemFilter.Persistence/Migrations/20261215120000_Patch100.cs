using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Noxy.NET.PoE2ItemFilter.Persistence.Changes;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Migrations;

// Patch 1.0.0 (full release): new base types, from the item lists on poe2db.tw.
[DbContext(typeof(GameDataContext))]
[Migration("20261215120000_Patch100")]
public class Patch100 : GameDataMigration
{
    protected override void Describe(GameDataChangeList changes)
    {
        changes.Add("Weapons: Bows", "Double Limb Bow");
        changes.Add("Weapons: Bows", "Greatbow");
        changes.Add("Weapons: Bows", "Heavy Bow");
        changes.Add("Weapons: Bows", "Snakewood Shortbow");
        changes.Add("Weapons: Bows", "Protector Bow");
        changes.Add("Weapons: Bows", "Rider Bow");
        changes.Add("Weapons: Bows", "Chieftain Bow");
        changes.Add("Weapons: Bows", "Warbow");
        changes.Add("Weapons: Bows", "Heartwood Shortbow");

        changes.Add("Weapons: Crossbows", "Cumbrous Crossbow");
        changes.Add("Weapons: Crossbows", "Dedalian Crossbow");
        changes.Add("Weapons: Crossbows", "Esoteric Crossbow");
        changes.Add("Weapons: Crossbows", "Taut Crossbow");
        changes.Add("Weapons: Crossbows", "Painted Crossbow");
        changes.Add("Weapons: Crossbows", "Intricate Crossbow");
        changes.Add("Weapons: Crossbows", "Infernal Crossbow");
        changes.Add("Weapons: Crossbows", "Extravagant Crossbow");
        changes.Add("Weapons: Crossbows", "Conscripted Instrument");

        changes.Add("Weapons: One-Hand Maces", "Lumen Mace");
        changes.Add("Weapons: One-Hand Maces", "Execratus Hammer");
        changes.Add("Weapons: One-Hand Maces", "Torment Club");
        changes.Add("Weapons: One-Hand Maces", "Kalguuran Forgehammer");
        changes.Add("Weapons: One-Hand Maces", "Calescent Hammer");
        changes.Add("Weapons: One-Hand Maces", "Flared Mace");
        changes.Add("Weapons: One-Hand Maces", "Battle Pick");

        changes.Add("Weapons: Two-Hand Maces", "Greatmace");
        changes.Add("Weapons: Two-Hand Maces", "Precise Greathammer");
        changes.Add("Weapons: Two-Hand Maces", "Giant Maul");
        changes.Add("Weapons: Two-Hand Maces", "Snakewood Greathammer");
        changes.Add("Weapons: Two-Hand Maces", "Blacksmith Maul");
        changes.Add("Weapons: Two-Hand Maces", "Zealot Greathammer");
        changes.Add("Weapons: Two-Hand Maces", "Aberrant Sledge");

        changes.Add("Weapons: Quarterstaves", "Anima Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Graceful Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Aeonic Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Reaching Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Barbarous Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Arcing Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Pious Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Warding Quarterstaff");

        changes.Add("Weapons: Sceptres", "Lupine Sceptre");
        changes.Add("Weapons: Sceptres", "Ochre Sceptre");
        changes.Add("Weapons: Sceptres", "Devouring Sceptre");
        changes.Add("Weapons: Sceptres", "Clasped Sceptre");
        changes.Add("Weapons: Sceptres", "Devotional Sceptre");
        changes.Add("Weapons: Sceptres", "Aromatic Sceptre");
        changes.Add("Weapons: Sceptres", "Chronal Sceptre");
        changes.Add("Weapons: Sceptres", "Hallowed Sceptre");

        changes.Add("Weapons: Spears", "Bladed Spear");
        changes.Add("Weapons: Spears", "Striking Spear");
        changes.Add("Weapons: Spears", "Steelhead Spear");
        changes.Add("Weapons: Spears", "Coursing Spear");
        changes.Add("Weapons: Spears", "Swift Spear");
        changes.Add("Weapons: Spears", "Temple Spear");

        changes.Add("Weapons: Staves", "Druidic Staff");
        changes.Add("Weapons: Staves", "Rending Staff");
        changes.Add("Weapons: Staves", "Icicle Staff");
        changes.Add("Weapons: Staves", "Dark Staff");
        changes.Add("Weapons: Staves", "Ravenous Staff");
        changes.Add("Weapons: Staves", "Permafrost Staff");
        changes.Add("Weapons: Staves", "[DNT-UNUSED] Unused Staff");
        changes.Add("Weapons: Staves", "Reflecting Staff");
        changes.Add("Weapons: Staves", "Perching Staff");
        changes.Add("Weapons: Staves", "Rotwood Oar");

        changes.Add("Weapons: Talismans", "Roaring Talisman");

        changes.Add("Weapons: Wands", "Acrid Wand");
        changes.Add("Weapons: Wands", "Offering Wand");
        changes.Add("Weapons: Wands", "Frigid Wand");
        changes.Add("Weapons: Wands", "Searing Wand");
        changes.Add("Weapons: Wands", "Torture Wand");
        changes.Add("Weapons: Wands", "Critical Wand");
        changes.Add("Weapons: Wands", "Primordial Wand");
        changes.Add("Weapons: Wands", "Twisted Wand");
        changes.Add("Weapons: Wands", "Runic Fork");

        changes.Add("Weapons: Claws", "Crude Claw");
        changes.Add("Weapons: Claws", "Pict Claw");
        changes.Add("Weapons: Claws", "Wolfbone Claw");
        changes.Add("Weapons: Claws", "Forked Claw");
        changes.Add("Weapons: Claws", "Plated Claw");
        changes.Add("Weapons: Claws", "Edged Claw");
        changes.Add("Weapons: Claws", "Arced Claw");
        changes.Add("Weapons: Claws", "Hooked Claw");
        changes.Add("Weapons: Claws", "Razorglass Claw");
        changes.Add("Weapons: Claws", "Sharktooth Claw");
        changes.Add("Weapons: Claws", "Armoured Claw");
        changes.Add("Weapons: Claws", "Piercing Claw");
        changes.Add("Weapons: Claws", "Talon Claw");

        changes.Add("Weapons: Daggers", "Ethereal Blade");
        changes.Add("Weapons: Daggers", "Glass Shank");
        changes.Add("Weapons: Daggers", "Crone Knife");
        changes.Add("Weapons: Daggers", "Simple Dagger");
        changes.Add("Weapons: Daggers", "Skinning Knife");
        changes.Add("Weapons: Daggers", "Moon Dagger");
        changes.Add("Weapons: Daggers", "Engraved Knife");
        changes.Add("Weapons: Daggers", "Obsidian Dagger");
        changes.Add("Weapons: Daggers", "Bloodletting Dagger");
        changes.Add("Weapons: Daggers", "Mail Breaker");
        changes.Add("Weapons: Daggers", "Phantom Kris");
        changes.Add("Weapons: Daggers", "Parrying Dagger");
        changes.Add("Weapons: Daggers", "Charged Dirk");
        changes.Add("Weapons: Daggers", "Cinquedea");
        changes.Add("Weapons: Daggers", "Hexed Blade");
        changes.Add("Weapons: Daggers", "Honed Dagger");
        changes.Add("Weapons: Daggers", "Crescent Dagger");
        changes.Add("Weapons: Daggers", "Ornate Knife");
        changes.Add("Weapons: Daggers", "Midnight Dirk");
        changes.Add("Weapons: Daggers", "Ritual Dagger");
        changes.Add("Weapons: Daggers", "Plate Piercer");
        changes.Add("Weapons: Daggers", "Spectral Kris");
        changes.Add("Weapons: Daggers", "Storm Dagger");
        changes.Add("Weapons: Daggers", "Winged Dagger");

        changes.Add("Weapons: Flails", "Splintered Flail");
        changes.Add("Weapons: Flails", "Chain Flail");
        changes.Add("Weapons: Flails", "Holy Flail");
        changes.Add("Weapons: Flails", "Iron Flail");
        changes.Add("Weapons: Flails", "Twin Flail");
        changes.Add("Weapons: Flails", "Slender Flail");
        changes.Add("Weapons: Flails", "Stone Flail");
        changes.Add("Weapons: Flails", "Ring Flail");
        changes.Add("Weapons: Flails", "Guarded Flail");
        changes.Add("Weapons: Flails", "Icicle Flail");
        changes.Add("Weapons: Flails", "Tearing Flail");
        changes.Add("Weapons: Flails", "Great Flail");
        changes.Add("Weapons: Flails", "Abyssal Flail");

        changes.Add("Weapons: One-Hand Axes", "Dull Hatchet");
        changes.Add("Weapons: One-Hand Axes", "Hook Axe");
        changes.Add("Weapons: One-Hand Axes", "Bearded Axe");
        changes.Add("Weapons: One-Hand Axes", "Extended Cleaver");
        changes.Add("Weapons: One-Hand Axes", "Bandit Hatchet");
        changes.Add("Weapons: One-Hand Axes", "Crescent Axe");
        changes.Add("Weapons: One-Hand Axes", "Carving Hatchet");
        changes.Add("Weapons: One-Hand Axes", "Sacrificial Axe");
        changes.Add("Weapons: One-Hand Axes", "Boarding Hatchet");
        changes.Add("Weapons: One-Hand Axes", "Fury Cleaver");
        changes.Add("Weapons: One-Hand Axes", "Battle Axe");
        changes.Add("Weapons: One-Hand Axes", "Profane Cleaver");
        changes.Add("Weapons: One-Hand Axes", "Dread Hatchet");

        changes.Add("Weapons: Two-Hand Axes", "Splitting Greataxe");
        changes.Add("Weapons: Two-Hand Axes", "Light Halberd");
        changes.Add("Weapons: Two-Hand Axes", "Executioner Greataxe");
        changes.Add("Weapons: Two-Hand Axes", "Arched Greataxe");
        changes.Add("Weapons: Two-Hand Axes", "Elegant Glaive");
        changes.Add("Weapons: Two-Hand Axes", "Savage Greataxe");
        changes.Add("Weapons: Two-Hand Axes", "Rending Halberd");
        changes.Add("Weapons: Two-Hand Axes", "Jagged Greataxe");
        changes.Add("Weapons: Two-Hand Axes", "Reaver Glaive");
        changes.Add("Weapons: Two-Hand Axes", "Ember Greataxe");
        changes.Add("Weapons: Two-Hand Axes", "Ceremonial Halberd");
        changes.Add("Weapons: Two-Hand Axes", "Monument Greataxe");
        changes.Add("Weapons: Two-Hand Axes", "Vile Greataxe");

        changes.Add("Weapons: One-Hand Swords", "Shortsword");
        changes.Add("Weapons: One-Hand Swords", "Broadsword");
        changes.Add("Weapons: One-Hand Swords", "Sanctuary Sword");
        changes.Add("Weapons: One-Hand Swords", "Scimitar");
        changes.Add("Weapons: One-Hand Swords", "Charred Shortsword");
        changes.Add("Weapons: One-Hand Swords", "Sickle Sword");
        changes.Add("Weapons: One-Hand Swords", "Slaughter Blade");
        changes.Add("Weapons: One-Hand Swords", "Treasured Blade");
        changes.Add("Weapons: One-Hand Swords", "Cutlass");
        changes.Add("Weapons: One-Hand Swords", "Runic Shortsword");
        changes.Add("Weapons: One-Hand Swords", "Kopis");
        changes.Add("Weapons: One-Hand Swords", "Commander Sword");
        changes.Add("Weapons: One-Hand Swords", "Falchion");
        changes.Add("Weapons: One-Hand Swords", "Gothic Sword");
        changes.Add("Weapons: One-Hand Swords", "Dark Blade");
        changes.Add("Weapons: One-Hand Swords", "Mortuary Sword");
        changes.Add("Weapons: One-Hand Swords", "Sabre");
        changes.Add("Weapons: One-Hand Swords", "Molten Shortsword");
        changes.Add("Weapons: One-Hand Swords", "Messer");
        changes.Add("Weapons: One-Hand Swords", "Machete");
        changes.Add("Weapons: One-Hand Swords", "Kalguuran Shortsword");
        changes.Add("Weapons: One-Hand Swords", "Imperial Sword");
        changes.Add("Weapons: One-Hand Swords", "Vampiric Sword");
        changes.Add("Weapons: One-Hand Swords", "Temporal Blade");

        changes.Add("Weapons: Two-Hand Swords", "Corroded Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Bastard Sword");
        changes.Add("Weapons: Two-Hand Swords", "Vampiric Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Rippled Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Ritual Sword");
        changes.Add("Weapons: Two-Hand Swords", "Arced Blade");
        changes.Add("Weapons: Two-Hand Swords", "Flourished Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Saw Blade");
        changes.Add("Weapons: Two-Hand Swords", "Arming Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Chieftain Sword");
        changes.Add("Weapons: Two-Hand Swords", "Claymore");
        changes.Add("Weapons: Two-Hand Swords", "Twilight Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Montante");
        changes.Add("Weapons: Two-Hand Swords", "Regalia Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Dread Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Greatsword");
        changes.Add("Weapons: Two-Hand Swords", "Khanda");
        changes.Add("Weapons: Two-Hand Swords", "Flamberge");
        changes.Add("Weapons: Two-Hand Swords", "Hungering Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Lithe Blade");
        changes.Add("Weapons: Two-Hand Swords", "Balanced Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Ancestral Sword");
        changes.Add("Weapons: Two-Hand Swords", "Ornate Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Holy Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Tyrant Blade");
        changes.Add("Weapons: Two-Hand Swords", "Covetous Blade");
        changes.Add("Weapons: Two-Hand Swords", "Cursed Blade");
        changes.Add("Weapons: Two-Hand Swords", "Primordial Blade");

        changes.Add("Weapons: Traps", "Basket Trap");
        changes.Add("Weapons: Traps", "Clay Trap");
        changes.Add("Weapons: Traps", "Clamping Trap");
        changes.Add("Weapons: Traps", "Urn Trap");
        changes.Add("Weapons: Traps", "Brazier Trap");
        changes.Add("Weapons: Traps", "Bladed Trap");
        changes.Add("Weapons: Traps", "Spike Trap");
        changes.Add("Weapons: Traps", "Conduit Trap");
        changes.Add("Weapons: Traps", "Snare Trap");
        changes.Add("Weapons: Traps", "Lead Trap");
        changes.Add("Weapons: Traps", "Medallion Trap");
        changes.Add("Weapons: Traps", "Clockwork Trap");
        changes.Add("Weapons: Traps", "Refined Trap");
        changes.Add("Weapons: Traps", "Jaw Trap");
        changes.Add("Weapons: Traps", "Amphora Trap");
        changes.Add("Weapons: Traps", "Arsonist's Trap");
        changes.Add("Weapons: Traps", "Lethal Trap");
        changes.Add("Weapons: Traps", "Voltaic Trap");
        changes.Add("Weapons: Traps", "Hook Trap");
        changes.Add("Weapons: Traps", "Heavy Trap");
        changes.Add("Weapons: Traps", "Mechanised Trap");
        changes.Add("Weapons: Traps", "Masterwork Trap");

        changes.Add("Belts", "Loaded Belt");

        changes.Add("Charms", "Cleansing Charm");

        changes.Add("Jewels", "Timeless Jewel");

        changes.Add("Flasks (Mana)", "Anemic Flask");

        changes.Add("Energy Shield: Foci", "Attuned Focus");
        changes.Add("Energy Shield: Foci", "Radiant Focus");
        changes.Add("Energy Shield: Foci", "Oracular Focus");
        changes.Add("Energy Shield: Foci", "Wreath Focus");
        changes.Add("Energy Shield: Foci", "Staghorn Focus");
        changes.Add("Energy Shield: Foci", "Jingling Focus");

        changes.Add("Armor: Chests", "Colosseum Plate");
        changes.Add("Armor: Chests", "Champion Cuirass");
        changes.Add("Armor: Chests", "Glorious Plate");
        changes.Add("Armor: Chests", "Conqueror Plate");
        changes.Add("Armor: Chests", "Abyssal Cuirass");
        changes.Add("Armor: Chests", "Barbarian Plate");
        changes.Add("Armor: Chests", "Rugged Cuirass");
        changes.Add("Armor: Chests", "Sandsworn Cuirass");

        changes.Add("Evasion: Chests", "Strider Vest");
        changes.Add("Evasion: Chests", "Hardleather Coat");
        changes.Add("Evasion: Chests", "Exquisite Vest");
        changes.Add("Evasion: Chests", "Belted Coat");
        changes.Add("Evasion: Chests", "Adorned Coat");
        changes.Add("Evasion: Chests", "Patchwork Vest");
        changes.Add("Evasion: Chests", "Hunting Coat");
        changes.Add("Evasion: Chests", "Riding Coat");

        changes.Add("Energy Shield: Chests", "Imperial Robe");
        changes.Add("Energy Shield: Chests", "Scholar's Raiment");
        changes.Add("Energy Shield: Chests", "Havoc Raiment");
        changes.Add("Energy Shield: Chests", "Arcane Raiment");
        changes.Add("Energy Shield: Chests", "Enlightened Robe");
        changes.Add("Energy Shield: Chests", "Avian Robe");
        changes.Add("Energy Shield: Chests", "Cursespeaker's Robe");
        changes.Add("Energy Shield: Chests", "Luxurious Robe");

        changes.Add("Armor/Evasion: Chests", "Lamellar Mail");
        changes.Add("Armor/Evasion: Chests", "Gladiator Armour");
        changes.Add("Armor/Evasion: Chests", "Heroic Armour");
        changes.Add("Armor/Evasion: Chests", "Tournament Mail");
        changes.Add("Armor/Evasion: Chests", "Overclad Armour");
        changes.Add("Armor/Evasion: Chests", "Ring Mail");
        changes.Add("Armor/Evasion: Chests", "Scoundrel Armour");
        changes.Add("Armor/Evasion: Chests", "Wanderer Armour");
        changes.Add("Armor/Evasion: Chests", "Maji Platemail");

        changes.Add("Armor/Energy Shield: Chests", "Gilded Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Venerated Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Revered Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Corvus Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Zenith Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Ancient Mail");
        changes.Add("Armor/Energy Shield: Chests", "Templar Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Bearskin Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Chain Vestments");

        changes.Add("Evasion/Energy Shield: Chests", "Clandestine Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Monastic Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Reckoner Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Umbral Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Assassin Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Oiled Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Evangelist Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Primal Markings");

        changes.Add("Armor: Boots", "Monument Greaves");
        changes.Add("Armor: Boots", "Totemic Greaves");
        changes.Add("Armor: Boots", "Plated Greaves");
        changes.Add("Armor: Boots", "Lionheart Greaves");

        changes.Add("Evasion: Boots", "Leatherplate Boots");
        changes.Add("Evasion: Boots", "Embroidered Boots");
        changes.Add("Evasion: Boots", "Bound Boots");
        changes.Add("Evasion: Boots", "Sleek Boots");

        changes.Add("Energy Shield: Boots", "Studded Sandals");
        changes.Add("Energy Shield: Boots", "Elaborate Sandals");
        changes.Add("Energy Shield: Boots", "Laced Sandals");
        changes.Add("Energy Shield: Boots", "Bangled Sandals");

        changes.Add("Armor/Evasion: Boots", "Flexile Sabatons");
        changes.Add("Armor/Evasion: Boots", "Bold Sabatons");
        changes.Add("Armor/Evasion: Boots", "Soldiering Sabatons");
        changes.Add("Armor/Evasion: Boots", "Goldwork Sabatons");

        changes.Add("Armor/Energy Shield: Boots", "Gilt Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Pious Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Ancient Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Adherent Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Bound Leggings");

        changes.Add("Evasion/Energy Shield: Boots", "Velour Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Bladed Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Wayfarer Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Silverbuckled Shoes");

        changes.Add("Armor: Gloves", "Titan Mitts");
        changes.Add("Armor: Gloves", "Destroyer Mitts");
        changes.Add("Armor: Gloves", "Plated Mitts");
        changes.Add("Armor: Gloves", "Elegant Mitts");

        changes.Add("Evasion: Gloves", "Hardened Bracers");
        changes.Add("Evasion: Gloves", "Hunting Bracers");
        changes.Add("Evasion: Gloves", "Swift Bracers");

        changes.Add("Energy Shield: Gloves", "Embroidered Gloves");
        changes.Add("Energy Shield: Gloves", "Adorned Gloves");
        changes.Add("Energy Shield: Gloves", "Ominous Gloves");
        changes.Add("Energy Shield: Gloves", "Embellished Gloves");

        changes.Add("Armor/Evasion: Gloves", "Burnished Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Ornate Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Ironmail Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Captain Gauntlets");

        changes.Add("Armor/Energy Shield: Gloves", "Righteous Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Signet Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Braided Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Heirloom Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Tethering Bands");

        changes.Add("Evasion/Energy Shield: Gloves", "Furtive Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Utility Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Bandage Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Cambric Wraps");

        changes.Add("Armor: Helmets", "Sentinel Greathelm");
        changes.Add("Armor: Helmets", "Goliath Greathelm");
        changes.Add("Armor: Helmets", "Guardian Greathelm");
        changes.Add("Armor: Helmets", "Corroded Greathelm");
        changes.Add("Armor: Helmets", "Mercenary Greathelm");
        changes.Add("Armor: Helmets", "Homeguard Greathelm");

        changes.Add("Evasion: Helmets", "Velvet Cap");
        changes.Add("Evasion: Helmets", "Covert Hood");
        changes.Add("Evasion: Helmets", "Plumed Cap");
        changes.Add("Evasion: Helmets", "Rotted Hood");
        changes.Add("Evasion: Helmets", "Wool Cap");
        changes.Add("Evasion: Helmets", "Narrow Hood");

        changes.Add("Energy Shield: Helmets", "Noble Circlet");
        changes.Add("Energy Shield: Helmets", "Twilight Tiara");
        changes.Add("Energy Shield: Helmets", "Magus Tiara");
        changes.Add("Energy Shield: Helmets", "Druidic Circlet");
        changes.Add("Energy Shield: Helmets", "Avian Tiara");
        changes.Add("Energy Shield: Helmets", "Desert Circlet");

        changes.Add("Armor/Evasion: Helmets", "Decorated Helm");
        changes.Add("Armor/Evasion: Helmets", "Gallant Helm");
        changes.Add("Armor/Evasion: Helmets", "Ancient Visor");
        changes.Add("Armor/Evasion: Helmets", "Domed Helm");
        changes.Add("Armor/Evasion: Helmets", "Engraved Helm");
        changes.Add("Armor/Evasion: Helmets", "Soldier Helm");

        changes.Add("Armor/Energy Shield: Helmets", "Lavish Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Archon Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Tenebrous Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Mailed Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Forest Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Zealot Crown");

        changes.Add("Evasion/Energy Shield: Helmets", "Shaded Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Death Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Oak Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Bandit Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Skulking Mask");

        changes.Add("Evasion: Shields", "Array Buckler");
        changes.Add("Evasion: Shields", "Aegis Buckler");
        changes.Add("Evasion: Shields", "Oak Buckler");
        changes.Add("Evasion: Shields", "Painted Buckler");
        changes.Add("Evasion: Shields", "Coiled Buckler");

        changes.Add("Armor/Evasion: Shields", "Mosaic Targe");
        changes.Add("Armor/Evasion: Shields", "Aureate Targe");
        changes.Add("Armor/Evasion: Shields", "Grand Targe");
        changes.Add("Armor/Evasion: Shields", "Ironwood Targe");
        changes.Add("Armor/Evasion: Shields", "Fur-lined Targe");
        changes.Add("Armor/Evasion: Shields", "Mercenary Targe");
        changes.Add("Armor/Evasion: Shields", "[DNT-UNUSED] Venerable Defender");

        changes.Add("Armor/Energy Shield: Shields", "Stoic Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Empyreal Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Deified Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Painted Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Engraved Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Descry Crest Shield");

        changes.Add("Armor: Shields", "Phalanx Tower Shield");
        changes.Add("Armor: Shields", "Defiant Tower Shield");
        changes.Add("Armor: Shields", "Blacksteel Tower Shield");
        changes.Add("Armor: Shields", "Aged Tower Shield");
        changes.Add("Armor: Shields", "Metalworked Tower Shield");
        changes.Add("Armor: Shields", "Cultist Tower Shield");

        changes.Add("Augments (Basic)", "Lesser Tempered Rune");
        changes.Add("Augments (Basic)", "Tempered Rune");
        changes.Add("Augments (Basic)", "Greater Tempered Rune");

        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Automation");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Malediction");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Targeting");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Rallying");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Radiance");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Severing");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Rippling");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Quaking");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Munitions");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Snares");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Abundance");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Squalls");
        changes.Add("Augments (Soul cores)", "Jiquani's Soul Core of Thundering");
        changes.Add("Augments (Soul cores)", "Atziri's Soul Core of Devotion");
        changes.Add("Augments (Soul cores)", "Atziri's Soul Core of Vitality");
        changes.Add("Augments (Soul cores)", "Atziri's Soul Core of Alacrity");
        changes.Add("Augments (Soul cores)", "Atziri's Soul Core of Inoculation");
        changes.Add("Augments (Soul cores)", "Soul Core of Vizoma");

        changes.Add("Augments (Unique)", "Rune of Liberation");

        changes.Add("Augments (Aldur)", "Ancient Rune of Extraction");
        changes.Add("Augments (Aldur)", "Ancient Rune of Blades");
        changes.Add("Augments (Aldur)", "Ancient Rune of Mechanism");

        changes.Add("Augments (Legacy)", "Legacy of Bramblejack");
        changes.Add("Augments (Legacy)", "Legacy of Blackbraid");
        changes.Add("Augments (Legacy)", "Legacy of Edyrn's Tusks");
        changes.Add("Augments (Legacy)", "Legacy of Kingsguard");
        changes.Add("Augments (Legacy)", "Legacy of Bristleboar");
        changes.Add("Augments (Legacy)", "Legacy of Foxshade");
        changes.Add("Augments (Legacy)", "Legacy of Ashrend");
        changes.Add("Augments (Legacy)", "Legacy of Briskwrap");
        changes.Add("Augments (Legacy)", "Legacy of The Unleashed");
        changes.Add("Augments (Legacy)", "Legacy of Horns of Brynden");
        changes.Add("Augments (Legacy)", "Legacy of Wings of Caelyn");
        changes.Add("Augments (Legacy)", "Legacy of Ezomyte Peak");
        changes.Add("Augments (Legacy)", "Legacy of Deidbell");
        changes.Add("Augments (Legacy)", "Legacy of Elevore");
        changes.Add("Augments (Legacy)", "Legacy of Starkonja's Head");
        changes.Add("Augments (Legacy)", "Legacy of Crown of Thorns");
        changes.Add("Augments (Legacy)", "Legacy of Greymake");
        changes.Add("Augments (Legacy)", "Legacy of Erian's Cobble");
        changes.Add("Augments (Legacy)", "Legacy of The Smiling Knight");
        changes.Add("Augments (Legacy)", "Legacy of The Vile Knight");
        changes.Add("Augments (Legacy)", "Legacy of Northpaw");
        changes.Add("Augments (Legacy)", "Legacy of Candlemaker");
        changes.Add("Augments (Legacy)", "Legacy of Deathblow");
        changes.Add("Augments (Legacy)", "Legacy of Legionstride");
        changes.Add("Augments (Legacy)", "Legacy of Trampletoe");
        changes.Add("Augments (Legacy)", "Legacy of Briarpatch");
        changes.Add("Augments (Legacy)", "Legacy of Bushwhack");
        changes.Add("Augments (Legacy)", "Legacy of Wanderlust");
        changes.Add("Augments (Legacy)", "Legacy of The Knight-errant");
        changes.Add("Augments (Legacy)", "Legacy of Obern's Bastion");
        changes.Add("Augments (Legacy)", "Legacy of Dionadair");
        changes.Add("Augments (Legacy)", "Legacy of Wulfsbane");
        changes.Add("Augments (Legacy)", "Legacy of Chernobog's Pillar");
        changes.Add("Augments (Legacy)", "Legacy of Alkem Eira");
        changes.Add("Augments (Legacy)", "Legacy of Oaksworn");
        changes.Add("Augments (Legacy)", "Legacy of Dunkelhalt");
        changes.Add("Augments (Legacy)", "Legacy of Rondel de Ezo");
        changes.Add("Augments (Legacy)", "Legacy of Brynhand's Mark");
        changes.Add("Augments (Legacy)", "Legacy of Trenchtimbre");
        changes.Add("Augments (Legacy)", "Legacy of Mjölner");
        changes.Add("Augments (Legacy)", "Legacy of Twisted Empyrean");
        changes.Add("Augments (Legacy)", "Legacy of Hoghunt");
        changes.Add("Augments (Legacy)", "Legacy of Hrimnor's Hymn");
        changes.Add("Augments (Legacy)", "Legacy of Brain Rattler");
        changes.Add("Augments (Legacy)", "Legacy of Lifesprig");
        changes.Add("Augments (Legacy)", "Legacy of Duality");
        changes.Add("Augments (Legacy)", "Legacy of Tyranny's Grip");
        changes.Add("Augments (Legacy)", "Legacy of The Sentry");
        changes.Add("Augments (Legacy)", "Legacy of Adonia's Ego");
        changes.Add("Augments (Legacy)", "Legacy of Cursecarver");
        changes.Add("Augments (Legacy)", "Legacy of Dusk Vigil");
        changes.Add("Augments (Legacy)", "Legacy of The Blood Thorn");
        changes.Add("Augments (Legacy)", "Legacy of Quill Rain");
        changes.Add("Augments (Legacy)", "Legacy of Ironbound");
        changes.Add("Augments (Legacy)", "Legacy of Amor Mandragora");
        changes.Add("Augments (Legacy)", "Legacy of Spiteful Floret");
        changes.Add("Augments (Legacy)", "Legacy of Svalinn");
        changes.Add("Augments (Legacy)", "Legacy of Keeper of the Arc");
        changes.Add("Augments (Legacy)", "Legacy of Olrovasara");
        changes.Add("Augments (Legacy)", "Legacy of Eyes of the Runefather");
        changes.Add("Augments (Legacy)", "Legacy of Serle's Grit");
        changes.Add("Augments (Legacy)", "Legacy of Runeseeker's Call");
        changes.Add("Augments (Legacy)", "Legacy of Facebreaker");
        changes.Add("Augments (Legacy)", "Legacy of Winter's Bite");
        changes.Add("Augments (Legacy)", "Legacy of Shiversting");
        changes.Add("Augments (Legacy)", "Legacy of Greentusk");
        changes.Add("Augments (Legacy)", "Legacy of Bluetongue");
        changes.Add("Augments (Legacy)", "Legacy of Redbeak");
        changes.Add("Augments (Legacy)", "Legacy of Aegis Aurora");
        changes.Add("Augments (Legacy)", "Legacy of The Fallen Formation");
        changes.Add("Augments (Legacy)", "Legacy of Seske's Spoon");
        changes.Add("Augments (Legacy)", "Legacy of Ervig's Cane");
        changes.Add("Augments (Legacy)", "Legacy of Gatecrasher");

        changes.Add("Augments (Idols)", "Idol of Estazunti");

        changes.Add("Omens (Basic)", "Omen of Chaotic Effectiveness");

        changes.Add("Fragments", "The Triskelion Reforged");
        changes.Add("Fragments", "Sacred Bloom");
        changes.Add("Fragments", "Petition Splinter");
        changes.Add("Fragments", "Runic Splinter");
        changes.Add("Fragments", "Ancient Reliquary Key");
        changes.Add("Fragments", "Timeworn Reliquary Key");
        changes.Add("Fragments", "Vaal Reliquary Key");
        changes.Add("Fragments", "Forgotten Reliquary Key");
        changes.Add("Fragments", "Visceral Reliquary Key");
        changes.Add("Fragments", "Shiny Reliquary Key");
        changes.Add("Fragments", "Archive Reliquary Key");
        changes.Add("Fragments", "Oubliette Reliquary Key");
        changes.Add("Fragments", "Cosmic Reliquary Key");
        changes.Add("Fragments", "Decaying Reliquary Key");
        changes.Add("Fragments", "Voidborn Reliquary Key");
        changes.Add("Fragments", "Zarokh's Reliquary Key");
        changes.Add("Fragments", "Sevira's First Signet");
        changes.Add("Fragments", "Sevira's Second Signet");
        changes.Add("Fragments", "Sevira's Third Signet");
        changes.Add("Fragments", "Test of Strength Barya");
        changes.Add("Fragments", "Test of Will Barya");
        changes.Add("Fragments", "Test of Cunning Barya");
        changes.Add("Fragments", "Test of Time Barya");

        changes.Add("Currency (Materials)", "Starlit Ore");
        changes.Add("Currency (Materials)", "Crimson Iron");
        changes.Add("Currency (Materials)", "Sanguine Iron");
        changes.Add("Currency (Materials)", "Sovereign Iron");
        changes.Add("Currency (Materials)", "Crimson Copper");
        changes.Add("Currency (Materials)", "Scarlet Hide");
        changes.Add("Currency (Materials)", "Incurable Hide");
        changes.Add("Currency (Materials)", "Undying Hide");
        changes.Add("Currency (Materials)", "Crimson Leather");
        changes.Add("Currency (Materials)", "Vermilion Gold");
        changes.Add("Currency (Materials)", "Auric Gold");
        changes.Add("Currency (Materials)", "Eternal Gold");
        changes.Add("Currency (Materials)", "Crimson Silver");
        changes.Add("Currency (Materials)", "Raw Bloodstone");

        changes.Add("Liquid Emotions", "Liquid Verisium");

        changes.Add("Currency (Misc)", "Albino Rhoa Feather");
        changes.Add("Currency (Misc)", "Yaomac's Orb of Sacrifice");
        changes.Add("Currency (Misc)", "Kopec's Orb of Sacrifice");
        changes.Add("Currency (Misc)", "Kamasa's Orb of Sacrifice");
        changes.Add("Currency (Misc)", "Yugul's Orb of Sacrifice");
        changes.Add("Currency (Misc)", "Rogue's Marker");
        changes.Add("Currency (Misc)", "Exotic Coinage");
        changes.Add("Currency (Misc)", "Broken Circle Artifact");
        changes.Add("Currency (Misc)", "Black Scythe Artifact");
        changes.Add("Currency (Misc)", "Order Artifact");
        changes.Add("Currency (Misc)", "Sun Artifact");
        changes.Add("Currency (Misc)", "Bloodvial of Komaki");
        changes.Add("Currency (Misc)", "Bloodvial of Eldra");
        changes.Add("Currency (Misc)", "Bloodvial of Rithva");
        changes.Add("Currency (Misc)", "Bloodvial of Sevira");
        changes.Add("Currency (Misc)", "Bloodstone of Sevira");
        changes.Add("Currency (Misc)", "Mark of Silas");

        changes.Add("Lineage Gems (Misc)", "Innocence's Ambition");
        changes.Add("Lineage Gems (Misc)", "Sin's Lament");
        changes.Add("Lineage Gems (Misc)", "Meginord's Pride");
        changes.Add("Lineage Gems (Misc)", "Hyrri's Draw");
        changes.Add("Lineage Gems (Misc)", "Ngamahu's Fire");
        changes.Add("Lineage Gems (Misc)", "Sevira's Devotion");
        changes.Add("Lineage Gems (Misc)", "Viridi's Lead");
        changes.Add("Lineage Gems (Misc)", "Sevira's Malice");
        changes.Add("Lineage Gems (Misc)", "Darktongue's Reproach");
        changes.Add("Lineage Gems (Misc)", "Greatwolf's Bane");
        changes.Add("Lineage Gems (Misc)", "Silas' Hunger");
        changes.Add("Lineage Gems (Misc)", "Lundara's Gale");
        changes.Add("Lineage Gems (Misc)", "Atziri's Call");
        changes.Add("Lineage Gems (Misc)", "Dreamer's Knell");

        changes.Add("Amulets (Restricted)", "Veridical Chain");
        changes.Add("Amulets (Restricted)", "Scarlet Pendant");

        changes.Add("Rings (Restricted)", "Abyssal Signet");
        changes.Add("Rings (Restricted)", "Two-Stone Ring");
        changes.Add("Rings (Restricted)", "Ring");
        changes.Add("Rings (Restricted)", "Refined Breach Ring");

        changes.Add("Demigod", "Golden Blade");
        changes.Add("Demigod", "Energy Blade");
        changes.Add("Demigod", "Golden Obi");
        changes.Add("Demigod", "Golden Hoop");
        changes.Add("Demigod", "Golden Mantle");
        changes.Add("Demigod", "Golden Plate");
        changes.Add("Demigod", "Golden Caligae");
        changes.Add("Demigod", "Golden Greaves");
        changes.Add("Demigod", "Golden Bracers");
        changes.Add("Demigod", "Golden Wreath");
        changes.Add("Demigod", "Golden Visage");
        changes.Add("Demigod", "Golden Flame");
        changes.Add("Demigod", "Golden Shield");

        // Runeforged and Runemastered variants, in the category of the item they are made from.
        changes.Add("Weapons: Bows", "Runeforged Crude Bow");
        changes.Add("Weapons: Bows", "Runeforged Shortbow");
        changes.Add("Weapons: Bows", "Runeforged Warden Bow");
        changes.Add("Weapons: Bows", "Runeforged Recurve Bow");
        changes.Add("Weapons: Bows", "Runeforged Composite Bow");
        changes.Add("Weapons: Bows", "Runeforged Dualstring Bow");
        changes.Add("Weapons: Bows", "Runeforged Zealot Bow");

        changes.Add("Weapons: Crossbows", "Runeforged Makeshift Crossbow");
        changes.Add("Weapons: Crossbows", "Runeforged Tense Crossbow");
        changes.Add("Weapons: Crossbows", "Runemastered Tense Crossbow");
        changes.Add("Weapons: Crossbows", "Runeforged Sturdy Crossbow");
        changes.Add("Weapons: Crossbows", "Runeforged Dyad Crossbow");
        changes.Add("Weapons: Crossbows", "Runemastered Dyad Crossbow");
        changes.Add("Weapons: Crossbows", "Runeforged Bombard Crossbow");

        changes.Add("Weapons: One-Hand Maces", "Runemastered Torment Club");
        changes.Add("Weapons: One-Hand Maces", "Runeforged Marching Mace");
        changes.Add("Weapons: One-Hand Maces", "Runeforged Wooden Club");
        changes.Add("Weapons: One-Hand Maces", "Runemastered Wooden Club");
        changes.Add("Weapons: One-Hand Maces", "Runeforged Slim Mace");
        changes.Add("Weapons: One-Hand Maces", "Runeforged Spiked Club");
        changes.Add("Weapons: One-Hand Maces", "Runeforged Warpick");
        changes.Add("Weapons: One-Hand Maces", "Runeforged Kalguuran Forgehammer");
        changes.Add("Weapons: One-Hand Maces", "Runeforged Morning Star");

        changes.Add("Weapons: Two-Hand Maces", "Runeforged Felled Greatclub");
        changes.Add("Weapons: Two-Hand Maces", "Runemastered Felled Greatclub");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Oak Greathammer");
        changes.Add("Weapons: Two-Hand Maces", "Runemastered Oak Greathammer");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Forge Maul");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Studded Greatclub");
        changes.Add("Weapons: Two-Hand Maces", "Runemastered Studded Greatclub");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Cultist Greathammer");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Temple Maul");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Leaden Greathammer");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Crumbling Maul");
        changes.Add("Weapons: Two-Hand Maces", "Runeforged Pointed Maul");
        changes.Add("Weapons: Two-Hand Maces", "Runemastered Aberrant Sledge");

        changes.Add("Weapons: Quarterstaves", "Runeforged Wrapped Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Runeforged Long Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Runemastered Long Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Runeforged Gothic Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Runemastered Gothic Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Runeforged Crescent Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Runeforged Steelpoint Quarterstaff");
        changes.Add("Weapons: Quarterstaves", "Runemastered Warding Quarterstaff");

        changes.Add("Weapons: Spears", "Runeforged Hardwood Spear");
        changes.Add("Weapons: Spears", "Runeforged Ironhead Spear");
        changes.Add("Weapons: Spears", "Runemastered Ironhead Spear");
        changes.Add("Weapons: Spears", "Runeforged Hunting Spear");
        changes.Add("Weapons: Spears", "Runeforged Winged Spear");
        changes.Add("Weapons: Spears", "Runeforged War Spear");
        changes.Add("Weapons: Spears", "Runeforged Forked Spear");
        changes.Add("Weapons: Spears", "Runeforged Barbed Spear");

        changes.Add("Weapons: Talismans", "Runeforged Changeling Talisman");
        changes.Add("Weapons: Talismans", "Runeforged Nettle Talisman");
        changes.Add("Weapons: Talismans", "Runemastered Nettle Talisman");
        changes.Add("Weapons: Talismans", "Runeforged Familial Talisman");
        changes.Add("Weapons: Talismans", "Runemastered Familial Talisman");
        changes.Add("Weapons: Talismans", "Runeforged Vicious Talisman");

        changes.Add("Weapons: Wands", "Runemastered Runic Fork");

        changes.Add("Weapons: Two-Hand Swords", "Runeforged Bastard Sword");
        changes.Add("Weapons: Two-Hand Swords", "Runemastered Vampiric Longsword");
        changes.Add("Weapons: Two-Hand Swords", "Runeforged Arced Blade");

        changes.Add("Belts", "Runemastered Heavy Belt");

        changes.Add("Energy Shield: Foci", "Runeforged Twig Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Woven Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Antler Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Engraved Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Tonal Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Crystal Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Voodoo Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Plumed Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Runed Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Whorl Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Elegant Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Attuned Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Magus Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Arrayed Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Cultist Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Hallowed Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Druidic Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Leyline Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Sacred Focus");
        changes.Add("Energy Shield: Foci", "Runeforged Tasalian Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Twig Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Woven Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Antler Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Engraved Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Tonal Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Crystal Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Voodoo Focus");
        changes.Add("Energy Shield: Foci", "Runemastered Plumed Focus");

        changes.Add("Amulets (Restricted)", "Runemastered Veridical Chain");

        changes.Add("Armor/Evasion/Energy Shield: Chests", "Runeforged Grasping Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Chain Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Rogue Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Vagabond Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Cloaked Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Explorer Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Scale Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Knight Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Ancestral Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Lamellar Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Gladiator Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Heroic Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Tournament Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Overclad Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Mantled Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Trailblazer Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Golden Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Dastard Armour");
        changes.Add("Armor/Evasion: Chests", "Runeforged Shrouded Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Death Mail");
        changes.Add("Armor/Evasion: Chests", "Runeforged Thane Mail");
        changes.Add("Armor/Evasion: Chests", "Runemastered Chain Mail");
        changes.Add("Armor/Evasion: Chests", "Runemastered Rogue Armour");
        changes.Add("Armor/Evasion: Chests", "Runemastered Vagabond Armour");
        changes.Add("Armor/Evasion: Chests", "Runemastered Cloaked Mail");
        changes.Add("Armor/Evasion: Chests", "Runemastered Explorer Armour");
        changes.Add("Armor/Evasion: Chests", "Runemastered Scale Mail");
        changes.Add("Armor/Evasion: Chests", "Runemastered Knight Armour");
        changes.Add("Armor/Evasion: Chests", "Runemastered Ancestral Mail");
        changes.Add("Armor/Evasion: Chests", "Runemastered Heroic Armour");

        changes.Add("Armor/Evasion/Energy Shield: Chests", "Runemastered Grasping Mail");
        changes.Add("Armor: Chests", "Runeforged Rusted Cuirass");
        changes.Add("Armor: Chests", "Runeforged Fur Plate");
        changes.Add("Armor: Chests", "Runeforged Iron Cuirass");
        changes.Add("Armor: Chests", "Runeforged Raider Plate");
        changes.Add("Armor: Chests", "Runeforged Maraketh Cuirass");
        changes.Add("Armor: Chests", "Runeforged Steel Plate");
        changes.Add("Armor: Chests", "Runeforged Full Plate");
        changes.Add("Armor: Chests", "Runeforged Vaal Cuirass");
        changes.Add("Armor: Chests", "Runeforged Juggernaut Plate");
        changes.Add("Armor: Chests", "Runeforged Chieftain Cuirass");
        changes.Add("Armor: Chests", "Runeforged Colosseum Plate");
        changes.Add("Armor: Chests", "Runeforged Champion Cuirass");
        changes.Add("Armor: Chests", "Runeforged Glorious Plate");
        changes.Add("Armor: Chests", "Runeforged Conqueror Plate");
        changes.Add("Armor: Chests", "Runeforged Abyssal Cuirass");
        changes.Add("Armor: Chests", "Runeforged Elegant Plate");
        changes.Add("Armor: Chests", "Runeforged Heavy Plate");
        changes.Add("Armor: Chests", "Runeforged Stone Cuirass");
        changes.Add("Armor: Chests", "Runeforged Soldier Cuirass");
        changes.Add("Armor: Chests", "Runeforged Ornate Plate");
        changes.Add("Armor: Chests", "Runeforged Utzaal Cuirass");
        changes.Add("Armor: Chests", "Runeforged Warlord Cuirass");
        changes.Add("Armor: Chests", "Runemastered Rusted Cuirass");
        changes.Add("Armor: Chests", "Runemastered Iron Cuirass");
        changes.Add("Armor: Chests", "Runemastered Raider Plate");
        changes.Add("Armor: Chests", "Runemastered Maraketh Cuirass");
        changes.Add("Armor: Chests", "Runemastered Steel Plate");
        changes.Add("Armor: Chests", "Runemastered Full Plate");
        changes.Add("Armor: Chests", "Runemastered Vaal Cuirass");

        changes.Add("Evasion: Chests", "Runeforged Leather Vest");
        changes.Add("Evasion: Chests", "Runeforged Quilted Vest");
        changes.Add("Evasion: Chests", "Runeforged Pathfinder Coat");
        changes.Add("Evasion: Chests", "Runeforged Shrouded Vest");
        changes.Add("Evasion: Chests", "Runeforged Rhoahide Coat");
        changes.Add("Evasion: Chests", "Runeforged Studded Vest");
        changes.Add("Evasion: Chests", "Runeforged Scout's Vest");
        changes.Add("Evasion: Chests", "Runeforged Serpentscale Coat");
        changes.Add("Evasion: Chests", "Runeforged Corsair Vest");
        changes.Add("Evasion: Chests", "Runeforged Smuggler Coat");
        changes.Add("Evasion: Chests", "Runeforged Strider Vest");
        changes.Add("Evasion: Chests", "Runeforged Hardleather Coat");
        changes.Add("Evasion: Chests", "Runeforged Belted Coat");
        changes.Add("Evasion: Chests", "Runeforged Adorned Coat");
        changes.Add("Evasion: Chests", "Runeforged Layered Vest");
        changes.Add("Evasion: Chests", "Runeforged Runner Vest");
        changes.Add("Evasion: Chests", "Runeforged Lizardscale Coat");
        changes.Add("Evasion: Chests", "Runeforged Swiftstalker Coat");
        changes.Add("Evasion: Chests", "Runeforged Slipstrike Vest");
        changes.Add("Evasion: Chests", "Runeforged Wyrmscale Coat");
        changes.Add("Evasion: Chests", "Runeforged Corsair Coat");
        changes.Add("Evasion: Chests", "Runemastered Leather Vest");
        changes.Add("Evasion: Chests", "Runemastered Quilted Vest");
        changes.Add("Evasion: Chests", "Runemastered Pathfinder Coat");
        changes.Add("Evasion: Chests", "Runemastered Shrouded Vest");
        changes.Add("Evasion: Chests", "Runemastered Rhoahide Coat");
        changes.Add("Evasion: Chests", "Runemastered Studded Vest");
        changes.Add("Evasion: Chests", "Runemastered Scout's Vest");
        changes.Add("Evasion: Chests", "Runemastered Serpentscale Coat");
        changes.Add("Evasion: Chests", "Runemastered Smuggler Coat");
        changes.Add("Evasion: Chests", "Runemastered Strider Vest");
        changes.Add("Evasion: Chests", "Runemastered Exquisite Vest");
        changes.Add("Evasion: Chests", "Runemastered Adorned Coat");

        changes.Add("Evasion: Chests", "Runeforged Exquisite Vest");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Hermit Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Waxed Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Marabout Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Wayfarer Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Anchorite Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Scalper's Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Scoundrel Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Ascetic Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Clandestine Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Monastic Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Reckoner Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Umbral Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Assassin Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Itinerant Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Hatungo Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Hawker's Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Primal Markings");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Sleek Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Rambler Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Falconer's Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runeforged Austere Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Hermit Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Waxed Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Marabout Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Wayfarer Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Anchorite Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Scalper's Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Torment Jacket");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Assassin Garb");
        changes.Add("Evasion/Energy Shield: Chests", "Runemastered Primal Markings");

        changes.Add("Energy Shield: Chests", "Runeforged Tattered Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Feathered Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Hexer's Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Bone Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Silk Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Keth Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Votive Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Altar Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Elementalist Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Mystic Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Imperial Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Scholar's Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Havoc Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Arcane Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Enlightened Robe");
        changes.Add("Energy Shield: Chests", "Runeforged River Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Adherent's Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Ceremonial Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Vile Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Flowing Raiment");
        changes.Add("Energy Shield: Chests", "Runeforged Sacramental Robe");
        changes.Add("Energy Shield: Chests", "Runeforged Feathered Raiment");
        changes.Add("Energy Shield: Chests", "Runemastered Tattered Robe");
        changes.Add("Energy Shield: Chests", "Runemastered Feathered Robe");
        changes.Add("Energy Shield: Chests", "Runemastered Hexer's Robe");
        changes.Add("Energy Shield: Chests", "Runemastered Bone Raiment");
        changes.Add("Energy Shield: Chests", "Runemastered Silk Robe");
        changes.Add("Energy Shield: Chests", "Runemastered Keth Raiment");
        changes.Add("Energy Shield: Chests", "Runemastered Votive Raiment");
        changes.Add("Energy Shield: Chests", "Runemastered Altar Robe");
        changes.Add("Energy Shield: Chests", "Runemastered Elementalist Robe");
        changes.Add("Energy Shield: Chests", "Runemastered Scholar's Raiment");
        changes.Add("Energy Shield: Chests", "Runemastered Havoc Raiment");
        changes.Add("Energy Shield: Chests", "Runemastered Arcane Raiment");

        changes.Add("Armor/Energy Shield: Chests", "Runeforged Pilgrim Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Pelt Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Mail Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Shaman Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Ironclad Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Sacrificial Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Cleric Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Tideseer Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Gilded Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Venerated Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Revered Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Corvus Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Zenith Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Occultist Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Plated Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Heartcarver Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Wolfskin Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Conjurer Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Death Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runeforged Seastorm Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Pilgrim Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Mail Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Shaman Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Ironclad Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Sacrificial Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Cleric Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Tideseer Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Gilded Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Revered Vestments");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Corvus Mantle");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Ornate Ringmail");
        changes.Add("Armor/Energy Shield: Chests", "Runemastered Ancient Mail");

        changes.Add("Armor: Boots", "Runeforged Rough Greaves");
        changes.Add("Armor: Boots", "Runeforged Iron Greaves");
        changes.Add("Armor: Boots", "Runeforged Bronze Greaves");
        changes.Add("Armor: Boots", "Runeforged Trimmed Greaves");
        changes.Add("Armor: Boots", "Runeforged Stone Greaves");
        changes.Add("Armor: Boots", "Runeforged Reefsteel Greaves");
        changes.Add("Armor: Boots", "Runeforged Monument Greaves");
        changes.Add("Armor: Boots", "Runeforged Totemic Greaves");
        changes.Add("Armor: Boots", "Runeforged Elegant Greaves");
        changes.Add("Armor: Boots", "Runeforged Carved Greaves");
        changes.Add("Armor: Boots", "Runeforged Bulwark Greaves");
        changes.Add("Armor: Boots", "Runeforged Ornate Greaves");
        changes.Add("Armor: Boots", "Runeforged Vaal Greaves");
        changes.Add("Armor: Boots", "Runeforged Tasalian Greaves");
        changes.Add("Armor: Boots", "Runemastered Rough Greaves");
        changes.Add("Armor: Boots", "Runemastered Iron Greaves");
        changes.Add("Armor: Boots", "Runemastered Bronze Greaves");
        changes.Add("Armor: Boots", "Runemastered Trimmed Greaves");
        changes.Add("Armor: Boots", "Runemastered Stone Greaves");

        changes.Add("Evasion: Boots", "Runeforged Rawhide Boots");
        changes.Add("Evasion: Boots", "Runeforged Laced Boots");
        changes.Add("Evasion: Boots", "Runeforged Embossed Boots");
        changes.Add("Evasion: Boots", "Runeforged Studded Boots");
        changes.Add("Evasion: Boots", "Runeforged Lizardscale Boots");
        changes.Add("Evasion: Boots", "Runeforged Flared Boots");
        changes.Add("Evasion: Boots", "Runeforged Leatherplate Boots");
        changes.Add("Evasion: Boots", "Runeforged Embroidered Boots");
        changes.Add("Evasion: Boots", "Runeforged Serpentscale Boots");
        changes.Add("Evasion: Boots", "Runeforged Cinched Boots");
        changes.Add("Evasion: Boots", "Runeforged Cavalry Boots");
        changes.Add("Evasion: Boots", "Runeforged Dragonscale Boots");
        changes.Add("Evasion: Boots", "Runeforged Drakeskin Boots");
        changes.Add("Evasion: Boots", "Runemastered Laced Boots");
        changes.Add("Evasion: Boots", "Runemastered Embossed Boots");
        changes.Add("Evasion: Boots", "Runemastered Studded Boots");
        changes.Add("Evasion: Boots", "Runemastered Lizardscale Boots");
        changes.Add("Evasion: Boots", "Runemastered Cinched Boots");

        changes.Add("Energy Shield: Boots", "Runeforged Straw Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Wrapped Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Lattice Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Silk Slippers");
        changes.Add("Energy Shield: Boots", "Runeforged Feathered Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Flax Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Studded Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Elaborate Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Elegant Slippers");
        changes.Add("Energy Shield: Boots", "Runeforged Dunerunner Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Bound Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Luxurious Slippers");
        changes.Add("Energy Shield: Boots", "Runeforged Sandsworn Sandals");
        changes.Add("Energy Shield: Boots", "Runeforged Sekhema Sandals");
        changes.Add("Energy Shield: Boots", "Runemastered Straw Sandals");
        changes.Add("Energy Shield: Boots", "Runemastered Wrapped Sandals");
        changes.Add("Energy Shield: Boots", "Runemastered Lattice Sandals");
        changes.Add("Energy Shield: Boots", "Runemastered Silk Slippers");
        changes.Add("Energy Shield: Boots", "Runemastered Feathered Sandals");

        changes.Add("Armor/Evasion: Boots", "Runeforged Mail Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Braced Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Stacked Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Covered Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Flexile Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Bold Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Bastion Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Veteran Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Noble Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Fortress Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runeforged Blacksteel Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runemastered Mail Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runemastered Braced Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runemastered Stacked Sabatons");
        changes.Add("Armor/Evasion: Boots", "Runemastered Covered Sabatons");

        changes.Add("Armor/Energy Shield: Boots", "Runeforged Padded Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Secured Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Pelt Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Weaver Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Gilt Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Pious Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Shamanistic Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Faithful Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Apostle Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Warlock Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runeforged Cryptic Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runemastered Secured Leggings");
        changes.Add("Armor/Energy Shield: Boots", "Runemastered Ancient Leggings");

        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Frayed Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Threaded Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Hunting Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Steelpoint Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Velour Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Bladed Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Treerunner Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Wanderer Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Charmed Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Quickslip Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runeforged Daggerfoot Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runemastered Threaded Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runemastered Hunting Shoes");
        changes.Add("Evasion/Energy Shield: Boots", "Runemastered Velour Shoes");

        changes.Add("Armor: Gloves", "Runeforged Stocky Mitts");
        changes.Add("Armor: Gloves", "Runeforged Riveted Mitts");
        changes.Add("Armor: Gloves", "Runeforged Tempered Mitts");
        changes.Add("Armor: Gloves", "Runeforged Bolstered Mitts");
        changes.Add("Armor: Gloves", "Runeforged Moulded Mitts");
        changes.Add("Armor: Gloves", "Runeforged Detailed Mitts");
        changes.Add("Armor: Gloves", "Runeforged Titan Mitts");
        changes.Add("Armor: Gloves", "Runeforged Destroyer Mitts");
        changes.Add("Armor: Gloves", "Runeforged Ancient Mitts");
        changes.Add("Armor: Gloves", "Runeforged Feathered Mitts");
        changes.Add("Armor: Gloves", "Runeforged Knightly Mitts");
        changes.Add("Armor: Gloves", "Runeforged Ornate Mitts");
        changes.Add("Armor: Gloves", "Runeforged Vaal Mitts");
        changes.Add("Armor: Gloves", "Runeforged Massive Mitts");
        changes.Add("Armor: Gloves", "Runemastered Stocky Mitts");
        changes.Add("Armor: Gloves", "Runemastered Riveted Mitts");
        changes.Add("Armor: Gloves", "Runemastered Tempered Mitts");
        changes.Add("Armor: Gloves", "Runemastered Bolstered Mitts");
        changes.Add("Armor: Gloves", "Runemastered Moulded Mitts");
        changes.Add("Armor: Gloves", "Runemastered Titan Mitts");

        changes.Add("Evasion: Gloves", "Runeforged Suede Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Firm Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Bound Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Sectioned Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Spined Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Fine Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Hardened Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Engraved Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Refined Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Spiked Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Stalking Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Grand Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Barbed Bracers");
        changes.Add("Evasion: Gloves", "Runeforged Polished Bracers");
        changes.Add("Evasion: Gloves", "Runemastered Suede Bracers");
        changes.Add("Evasion: Gloves", "Runemastered Firm Bracers");
        changes.Add("Evasion: Gloves", "Runemastered Sectioned Bracers");
        changes.Add("Evasion: Gloves", "Runemastered Spined Bracers");
        changes.Add("Evasion: Gloves", "Runemastered Fine Bracers");

        changes.Add("Energy Shield: Gloves", "Runeforged Torn Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Sombre Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Stitched Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Jewelled Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Intricate Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Pauascale Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Embroidered Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Adorned Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Baroque Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Gold Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Grim Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Opulent Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Vaal Gloves");
        changes.Add("Energy Shield: Gloves", "Runeforged Sirenscale Gloves");
        changes.Add("Energy Shield: Gloves", "Runemastered Torn Gloves");
        changes.Add("Energy Shield: Gloves", "Runemastered Sombre Gloves");
        changes.Add("Energy Shield: Gloves", "Runemastered Stitched Gloves");
        changes.Add("Energy Shield: Gloves", "Runemastered Jewelled Gloves");
        changes.Add("Energy Shield: Gloves", "Runemastered Intricate Gloves");
        changes.Add("Energy Shield: Gloves", "Runemastered Pauascale Gloves");
        changes.Add("Energy Shield: Gloves", "Runemastered Embroidered Gloves");

        changes.Add("Armor/Evasion: Gloves", "Runeforged Ringmail Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Layered Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Doubled Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Plate Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Burnished Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Ornate Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Zealot Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Steelmail Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Commander Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Cultist Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runeforged Blacksteel Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runemastered Ringmail Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runemastered Layered Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runemastered Doubled Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runemastered Plate Gauntlets");
        changes.Add("Armor/Evasion: Gloves", "Runemastered Burnished Gauntlets");

        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Rope Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Aged Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Goldcast Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Kalguuran Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Righteous Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Signet Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Ornate Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Bound Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Ancient Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Gleaming Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runeforged Adherent Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runemastered Rope Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runemastered Aged Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runemastered Goldcast Cuffs");
        changes.Add("Armor/Energy Shield: Gloves", "Runemastered Verisium Cuffs");

        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Gauze Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Linen Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Spiral Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Buckled Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Furtive Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Utility Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Adorned Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged War Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Elegant Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Vaal Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runeforged Secured Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runemastered Linen Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runemastered Spiral Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runemastered Buckled Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runemastered Furtive Wraps");
        changes.Add("Evasion/Energy Shield: Gloves", "Runemastered Utility Wraps");

        changes.Add("Armor: Helmets", "Runeforged Rusted Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Soldier Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Wrapped Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Spired Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Elite Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Warrior Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Commander Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Fierce Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Sentinel Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Goliath Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Guardian Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Elegant Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Noble Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Warmonger Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Masked Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Paragon Greathelm");
        changes.Add("Armor: Helmets", "Runeforged Imperial Greathelm");
        changes.Add("Armor: Helmets", "Runemastered Rusted Greathelm");
        changes.Add("Armor: Helmets", "Runemastered Soldier Greathelm");
        changes.Add("Armor: Helmets", "Runemastered Wrapped Greathelm");
        changes.Add("Armor: Helmets", "Runemastered Spired Greathelm");
        changes.Add("Armor: Helmets", "Runemastered Elite Greathelm");
        changes.Add("Armor: Helmets", "Runemastered Warrior Greathelm");
        changes.Add("Armor: Helmets", "Runemastered Fierce Greathelm");

        changes.Add("Evasion: Helmets", "Runeforged Shabby Hood");
        changes.Add("Evasion: Helmets", "Runeforged Felt Cap");
        changes.Add("Evasion: Helmets", "Runeforged Lace Hood");
        changes.Add("Evasion: Helmets", "Runeforged Swathed Cap");
        changes.Add("Evasion: Helmets", "Runeforged Hunter Hood");
        changes.Add("Evasion: Helmets", "Runeforged Viper Cap");
        changes.Add("Evasion: Helmets", "Runeforged Corsair Cap");
        changes.Add("Evasion: Helmets", "Runeforged Leatherbound Hood");
        changes.Add("Evasion: Helmets", "Runeforged Velvet Cap");
        changes.Add("Evasion: Helmets", "Runeforged Covert Hood");
        changes.Add("Evasion: Helmets", "Runeforged Plumed Cap");
        changes.Add("Evasion: Helmets", "Runeforged Wrapped Cap");
        changes.Add("Evasion: Helmets", "Runeforged Deerstalker Hood");
        changes.Add("Evasion: Helmets", "Runeforged Woven Cap");
        changes.Add("Evasion: Helmets", "Runeforged Desert Cap");
        changes.Add("Evasion: Helmets", "Runeforged Trapper Hood");
        changes.Add("Evasion: Helmets", "Runeforged Freebooter Cap");
        changes.Add("Evasion: Helmets", "Runemastered Lace Hood");
        changes.Add("Evasion: Helmets", "Runemastered Felt Cap");
        changes.Add("Evasion: Helmets", "Runemastered Hunter Hood");
        changes.Add("Evasion: Helmets", "Runemastered Viper Cap");
        changes.Add("Evasion: Helmets", "Runemastered Corsair Cap");
        changes.Add("Evasion: Helmets", "Runemastered Leatherbound Hood");
        changes.Add("Evasion: Helmets", "Runemastered Velvet Cap");
        changes.Add("Evasion: Helmets", "Runemastered Covert Hood");
        changes.Add("Evasion: Helmets", "Runemastered Plumed Cap");

        changes.Add("Energy Shield: Helmets", "Runeforged Twig Circlet");
        changes.Add("Energy Shield: Helmets", "Runeforged Wicker Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Beaded Circlet");
        changes.Add("Energy Shield: Helmets", "Runeforged Chain Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Feathered Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Gold Circlet");
        changes.Add("Energy Shield: Helmets", "Runeforged Vermeil Circlet");
        changes.Add("Energy Shield: Helmets", "Runeforged Jade Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Noble Circlet");
        changes.Add("Energy Shield: Helmets", "Runeforged Twilight Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Magus Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Sandsworn Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Jungle Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Skycrown Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Sorcerous Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Kamasan Tiara");
        changes.Add("Energy Shield: Helmets", "Runeforged Ancestral Tiara");
        changes.Add("Energy Shield: Helmets", "Runemastered Twig Circlet");
        changes.Add("Energy Shield: Helmets", "Runemastered Wicker Tiara");
        changes.Add("Energy Shield: Helmets", "Runemastered Beaded Circlet");
        changes.Add("Energy Shield: Helmets", "Runemastered Chain Tiara");
        changes.Add("Energy Shield: Helmets", "Runemastered Feathered Tiara");
        changes.Add("Energy Shield: Helmets", "Runemastered Gold Circlet");
        changes.Add("Energy Shield: Helmets", "Runemastered Vermeil Circlet");
        changes.Add("Energy Shield: Helmets", "Runemastered Jade Tiara");
        changes.Add("Energy Shield: Helmets", "Runemastered Twilight Tiara");
        changes.Add("Energy Shield: Helmets", "Runemastered Magus Tiara");

        changes.Add("Armor/Evasion: Helmets", "Runeforged Brimmed Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Guarded Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Visored Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Cowled Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Shielded Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Closed Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Decorated Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Gallant Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Cabalist Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Gladiatorial Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Warded Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Cryptic Helm");
        changes.Add("Armor/Evasion: Helmets", "Runeforged Champion Helm");
        changes.Add("Armor/Evasion: Helmets", "Runemastered Brimmed Helm");
        changes.Add("Armor/Evasion: Helmets", "Runemastered Guarded Helm");
        changes.Add("Armor/Evasion: Helmets", "Runemastered Visored Helm");
        changes.Add("Armor/Evasion: Helmets", "Runemastered Cowled Helm");
        changes.Add("Armor/Evasion: Helmets", "Runemastered Shielded Helm");
        changes.Add("Armor/Evasion: Helmets", "Runemastered Decorated Helm");
        changes.Add("Armor/Evasion: Helmets", "Runemastered Ancient Visor");

        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Iron Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Horned Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Cultist Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Martyr Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Heavy Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Spiritbone Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Lavish Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Archon Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Hallowed Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Inquisitor Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Druidic Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Saintly Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Divine Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runeforged Cryptic Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runemastered Iron Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runemastered Horned Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runemastered Cultist Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runemastered Martyr Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runemastered Heavy Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runemastered Spiritbone Crown");
        changes.Add("Armor/Energy Shield: Helmets", "Runemastered Tenebrous Crown");

        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Hewn Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Face Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Hooded Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Veiled Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Tribal Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Solid Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Shaded Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Death Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Pariah Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Avian Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Brigand Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Faridun Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Soaring Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runeforged Grinning Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runemastered Hewn Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runemastered Face Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runemastered Hooded Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runemastered Veiled Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runemastered Tribal Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runemastered Solid Mask");
        changes.Add("Evasion/Energy Shield: Helmets", "Runemastered Death Mask");

        changes.Add("Evasion: Shields", "Runeforged Leather Buckler");
        changes.Add("Evasion: Shields", "Runeforged Wooden Buckler");
        changes.Add("Evasion: Shields", "Runeforged Plated Buckler");
        changes.Add("Evasion: Shields", "Runeforged Iron Buckler");
        changes.Add("Evasion: Shields", "Runeforged Ridged Buckler");
        changes.Add("Evasion: Shields", "Runeforged Spiked Buckler");
        changes.Add("Evasion: Shields", "Runeforged Ringed Buckler");
        changes.Add("Evasion: Shields", "Runeforged Edged Buckler");
        changes.Add("Evasion: Shields", "Runeforged Laminate Buckler");
        changes.Add("Evasion: Shields", "Runeforged Pearl Buckler");
        changes.Add("Evasion: Shields", "Runeforged Ornate Buckler");
        changes.Add("Evasion: Shields", "Runeforged Array Buckler");
        changes.Add("Evasion: Shields", "Runeforged Aegis Buckler");
        changes.Add("Evasion: Shields", "Runeforged Spikeward Buckler");
        changes.Add("Evasion: Shields", "Runeforged Jingling Buckler");
        changes.Add("Evasion: Shields", "Runeforged Bladeguard Buckler");
        changes.Add("Evasion: Shields", "Runeforged Gutspike Buckler");
        changes.Add("Evasion: Shields", "Runeforged Ancient Buckler");
        changes.Add("Evasion: Shields", "Runeforged Desert Buckler");
        changes.Add("Evasion: Shields", "Runemastered Leather Buckler");
        changes.Add("Evasion: Shields", "Runemastered Wooden Buckler");
        changes.Add("Evasion: Shields", "Runemastered Plated Buckler");
        changes.Add("Evasion: Shields", "Runemastered Iron Buckler");
        changes.Add("Evasion: Shields", "Runemastered Ridged Buckler");
        changes.Add("Evasion: Shields", "Runemastered Spiked Buckler");
        changes.Add("Evasion: Shields", "Runemastered Ornate Buckler");
        changes.Add("Evasion: Shields", "Runemastered Array Buckler");

        changes.Add("Armor/Evasion: Shields", "Runeforged Hardwood Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Pelage Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Studded Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Crescent Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Chiseled Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Feathered Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Stratified Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Carved Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Mosaic Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Aureate Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Grand Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Polished Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Stone Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Avian Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Mammoth Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Baroque Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Soaring Targe");
        changes.Add("Armor/Evasion: Shields", "Runeforged Golden Targe");
        changes.Add("Armor/Evasion: Shields", "Runemastered Hardwood Targe");
        changes.Add("Armor/Evasion: Shields", "Runemastered Crescent Targe");
        changes.Add("Armor/Evasion: Shields", "Runemastered Venerable Defender");

        changes.Add("Armor/Energy Shield: Shields", "Runeforged Blazon Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Sigil Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Emblem Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Jingling Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Sectarian Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Omen Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Wayward Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Seer Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Stoic Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Empyreal Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Deified Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Dekharan Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Quartered Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Glowering Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Intricate Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Sekheman Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Vaal Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runeforged Blacksteel Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runemastered Blazon Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runemastered Sigil Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runemastered Emblem Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runemastered Jingling Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runemastered Omen Crest Shield");
        changes.Add("Armor/Energy Shield: Shields", "Runemastered Intricate Crest Shield");

        changes.Add("Armor: Shields", "Runeforged Splintered Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Painted Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Braced Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Barricade Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Effigial Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Rampart Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Heraldric Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Stone Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Crucible Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Ancestor Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Phalanx Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Defiant Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Blacksteel Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Bulwark Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Noble Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Goldworked Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Royal Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Fortress Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Vaal Tower Shield");
        changes.Add("Armor: Shields", "Runeforged Tawhoan Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Splintered Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Painted Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Braced Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Barricade Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Rampart Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Heraldric Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Blacksteel Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Vaal Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Glacial Fortress");

        // Never dropped by the environment: they are only there if a player drops them. A filter can still match them.
        changes.MarkUndroppable(
            "Omen of Chaotic Rarity",
            "Omen of Chaotic Quantity",
            "Omen of Chaotic Monsters",
            "Omen of Chaotic Effectiveness");

        changes.MarkUndroppable(
            "Legacy of Bramblejack",
            "Legacy of Blackbraid",
            "Legacy of Edyrn's Tusks",
            "Legacy of Kingsguard",
            "Legacy of Bristleboar",
            "Legacy of Foxshade",
            "Legacy of Ashrend",
            "Legacy of Briskwrap",
            "Legacy of The Unleashed",
            "Legacy of Horns of Brynden",
            "Legacy of Wings of Caelyn",
            "Legacy of Ezomyte Peak",
            "Legacy of Deidbell",
            "Legacy of Elevore",
            "Legacy of Starkonja's Head",
            "Legacy of Crown of Thorns",
            "Legacy of Greymake",
            "Legacy of Erian's Cobble",
            "Legacy of The Smiling Knight",
            "Legacy of The Vile Knight",
            "Legacy of Northpaw",
            "Legacy of Candlemaker",
            "Legacy of Deathblow",
            "Legacy of Legionstride",
            "Legacy of Trampletoe",
            "Legacy of Briarpatch",
            "Legacy of Bushwhack",
            "Legacy of Wanderlust",
            "Legacy of The Knight-errant",
            "Legacy of Obern's Bastion",
            "Legacy of Dionadair",
            "Legacy of Wulfsbane",
            "Legacy of Chernobog's Pillar",
            "Legacy of Alkem Eira",
            "Legacy of Oaksworn",
            "Legacy of Dunkelhalt",
            "Legacy of Rondel de Ezo",
            "Legacy of Brynhand's Mark",
            "Legacy of Trenchtimbre",
            "Legacy of Mjölner",
            "Legacy of Twisted Empyrean",
            "Legacy of Hoghunt",
            "Legacy of Hrimnor's Hymn",
            "Legacy of Brain Rattler",
            "Legacy of Lifesprig",
            "Legacy of Duality",
            "Legacy of Tyranny's Grip",
            "Legacy of The Sentry",
            "Legacy of Adonia's Ego",
            "Legacy of Cursecarver",
            "Legacy of Dusk Vigil",
            "Legacy of The Blood Thorn",
            "Legacy of Quill Rain",
            "Legacy of Ironbound",
            "Legacy of Amor Mandragora",
            "Legacy of Spiteful Floret",
            "Legacy of Svalinn",
            "Legacy of Keeper of the Arc",
            "Legacy of Olrovasara",
            "Legacy of Eyes of the Runefather",
            "Legacy of Serle's Grit",
            "Legacy of Runeseeker's Call",
            "Legacy of Facebreaker",
            "Legacy of Winter's Bite",
            "Legacy of Shiversting",
            "Legacy of Greentusk",
            "Legacy of Bluetongue",
            "Legacy of Redbeak",
            "Legacy of Aegis Aurora",
            "Legacy of The Fallen Formation",
            "Legacy of Seske's Spoon",
            "Legacy of Ervig's Cane",
            "Legacy of Gatecrasher");

        changes.MarkUndroppable(
            "Runeforged Crude Bow",
            "Runeforged Shortbow",
            "Runeforged Warden Bow",
            "Runeforged Recurve Bow",
            "Runeforged Composite Bow",
            "Runeforged Dualstring Bow",
            "Runeforged Zealot Bow",
            "Runeforged Makeshift Crossbow",
            "Runeforged Tense Crossbow",
            "Runemastered Tense Crossbow",
            "Runeforged Sturdy Crossbow",
            "Runeforged Dyad Crossbow",
            "Runemastered Dyad Crossbow",
            "Runeforged Bombard Crossbow",
            "Runemastered Torment Club",
            "Runeforged Marching Mace",
            "Runeforged Wooden Club",
            "Runemastered Wooden Club",
            "Runeforged Slim Mace",
            "Runeforged Spiked Club",
            "Runeforged Warpick",
            "Runeforged Kalguuran Forgehammer",
            "Runeforged Morning Star",
            "Runeforged Felled Greatclub",
            "Runemastered Felled Greatclub",
            "Runeforged Oak Greathammer",
            "Runemastered Oak Greathammer",
            "Runeforged Forge Maul",
            "Runeforged Studded Greatclub",
            "Runemastered Studded Greatclub",
            "Runeforged Cultist Greathammer",
            "Runeforged Temple Maul",
            "Runeforged Leaden Greathammer",
            "Runeforged Crumbling Maul",
            "Runeforged Pointed Maul",
            "Runemastered Aberrant Sledge",
            "Runeforged Wrapped Quarterstaff",
            "Runeforged Long Quarterstaff",
            "Runemastered Long Quarterstaff",
            "Runeforged Gothic Quarterstaff",
            "Runemastered Gothic Quarterstaff",
            "Runeforged Crescent Quarterstaff",
            "Runeforged Steelpoint Quarterstaff",
            "Runemastered Warding Quarterstaff",
            "Runeforged Hardwood Spear",
            "Runeforged Ironhead Spear",
            "Runemastered Ironhead Spear",
            "Runeforged Hunting Spear",
            "Runeforged Winged Spear",
            "Runeforged War Spear",
            "Runeforged Forked Spear",
            "Runeforged Barbed Spear",
            "Runeforged Changeling Talisman",
            "Runeforged Nettle Talisman",
            "Runemastered Nettle Talisman",
            "Runeforged Familial Talisman",
            "Runemastered Familial Talisman",
            "Runeforged Vicious Talisman",
            "Runemastered Runic Fork",
            "Runeforged Bastard Sword",
            "Runemastered Vampiric Longsword",
            "Runeforged Arced Blade",
            "Runemastered Heavy Belt",
            "Runeforged Twig Focus",
            "Runeforged Woven Focus",
            "Runeforged Antler Focus",
            "Runeforged Engraved Focus",
            "Runeforged Tonal Focus",
            "Runeforged Crystal Focus",
            "Runeforged Voodoo Focus",
            "Runeforged Plumed Focus",
            "Runeforged Runed Focus",
            "Runeforged Whorl Focus",
            "Runeforged Elegant Focus",
            "Runeforged Attuned Focus",
            "Runeforged Magus Focus",
            "Runeforged Arrayed Focus",
            "Runeforged Cultist Focus",
            "Runeforged Hallowed Focus",
            "Runeforged Druidic Focus",
            "Runeforged Leyline Focus",
            "Runeforged Sacred Focus",
            "Runeforged Tasalian Focus",
            "Runemastered Twig Focus",
            "Runemastered Woven Focus",
            "Runemastered Antler Focus",
            "Runemastered Engraved Focus",
            "Runemastered Tonal Focus",
            "Runemastered Crystal Focus",
            "Runemastered Voodoo Focus",
            "Runemastered Plumed Focus",
            "Runemastered Veridical Chain",
            "Runeforged Grasping Mail",
            "Runeforged Chain Mail",
            "Runeforged Rogue Armour",
            "Runeforged Vagabond Armour",
            "Runeforged Cloaked Mail",
            "Runeforged Explorer Armour",
            "Runeforged Scale Mail",
            "Runeforged Knight Armour",
            "Runeforged Ancestral Mail",
            "Runeforged Lamellar Mail",
            "Runeforged Gladiator Armour",
            "Runeforged Heroic Armour",
            "Runeforged Tournament Mail",
            "Runeforged Overclad Armour",
            "Runeforged Mantled Mail",
            "Runeforged Trailblazer Armour",
            "Runeforged Golden Mail",
            "Runeforged Dastard Armour",
            "Runeforged Shrouded Mail",
            "Runeforged Death Mail",
            "Runeforged Thane Mail",
            "Runemastered Chain Mail",
            "Runemastered Rogue Armour",
            "Runemastered Vagabond Armour",
            "Runemastered Cloaked Mail",
            "Runemastered Explorer Armour",
            "Runemastered Scale Mail",
            "Runemastered Knight Armour",
            "Runemastered Ancestral Mail",
            "Runemastered Heroic Armour",
            "Runemastered Grasping Mail",
            "Runeforged Rusted Cuirass",
            "Runeforged Fur Plate",
            "Runeforged Iron Cuirass",
            "Runeforged Raider Plate",
            "Runeforged Maraketh Cuirass",
            "Runeforged Steel Plate",
            "Runeforged Full Plate",
            "Runeforged Vaal Cuirass",
            "Runeforged Juggernaut Plate",
            "Runeforged Chieftain Cuirass",
            "Runeforged Colosseum Plate",
            "Runeforged Champion Cuirass",
            "Runeforged Glorious Plate",
            "Runeforged Conqueror Plate",
            "Runeforged Abyssal Cuirass",
            "Runeforged Elegant Plate",
            "Runeforged Heavy Plate",
            "Runeforged Stone Cuirass",
            "Runeforged Soldier Cuirass",
            "Runeforged Ornate Plate",
            "Runeforged Utzaal Cuirass",
            "Runeforged Warlord Cuirass",
            "Runemastered Rusted Cuirass",
            "Runemastered Iron Cuirass",
            "Runemastered Raider Plate",
            "Runemastered Maraketh Cuirass",
            "Runemastered Steel Plate",
            "Runemastered Full Plate",
            "Runemastered Vaal Cuirass",
            "Runeforged Leather Vest",
            "Runeforged Quilted Vest",
            "Runeforged Pathfinder Coat",
            "Runeforged Shrouded Vest",
            "Runeforged Rhoahide Coat",
            "Runeforged Studded Vest",
            "Runeforged Scout's Vest",
            "Runeforged Serpentscale Coat",
            "Runeforged Corsair Vest",
            "Runeforged Smuggler Coat",
            "Runeforged Strider Vest",
            "Runeforged Hardleather Coat",
            "Runeforged Belted Coat",
            "Runeforged Adorned Coat",
            "Runeforged Layered Vest",
            "Runeforged Runner Vest",
            "Runeforged Lizardscale Coat",
            "Runeforged Swiftstalker Coat",
            "Runeforged Slipstrike Vest",
            "Runeforged Wyrmscale Coat",
            "Runeforged Corsair Coat",
            "Runemastered Leather Vest",
            "Runemastered Quilted Vest",
            "Runemastered Pathfinder Coat",
            "Runemastered Shrouded Vest",
            "Runemastered Rhoahide Coat",
            "Runemastered Studded Vest",
            "Runemastered Scout's Vest",
            "Runemastered Serpentscale Coat",
            "Runemastered Smuggler Coat",
            "Runemastered Strider Vest",
            "Runemastered Exquisite Vest",
            "Runemastered Adorned Coat",
            "Runeforged Exquisite Vest",
            "Runeforged Hermit Garb",
            "Runeforged Waxed Jacket",
            "Runeforged Marabout Garb",
            "Runeforged Wayfarer Jacket",
            "Runeforged Anchorite Garb",
            "Runeforged Scalper's Jacket",
            "Runeforged Scoundrel Jacket",
            "Runeforged Ascetic Garb",
            "Runeforged Clandestine Jacket",
            "Runeforged Monastic Garb",
            "Runeforged Reckoner Jacket",
            "Runeforged Umbral Garb",
            "Runeforged Assassin Garb",
            "Runeforged Itinerant Jacket",
            "Runeforged Hatungo Garb",
            "Runeforged Hawker's Jacket",
            "Runeforged Primal Markings",
            "Runeforged Sleek Jacket",
            "Runeforged Rambler Jacket",
            "Runeforged Falconer's Jacket",
            "Runeforged Austere Garb",
            "Runemastered Hermit Garb",
            "Runemastered Waxed Jacket",
            "Runemastered Marabout Garb",
            "Runemastered Wayfarer Jacket",
            "Runemastered Anchorite Garb",
            "Runemastered Scalper's Jacket",
            "Runemastered Torment Jacket",
            "Runemastered Assassin Garb",
            "Runemastered Primal Markings",
            "Runeforged Tattered Robe",
            "Runeforged Feathered Robe",
            "Runeforged Hexer's Robe",
            "Runeforged Bone Raiment",
            "Runeforged Silk Robe",
            "Runeforged Keth Raiment",
            "Runeforged Votive Raiment",
            "Runeforged Altar Robe",
            "Runeforged Elementalist Robe",
            "Runeforged Mystic Raiment",
            "Runeforged Imperial Robe",
            "Runeforged Scholar's Raiment",
            "Runeforged Havoc Raiment",
            "Runeforged Arcane Raiment",
            "Runeforged Enlightened Robe",
            "Runeforged River Raiment",
            "Runeforged Adherent's Raiment",
            "Runeforged Ceremonial Robe",
            "Runeforged Vile Robe",
            "Runeforged Flowing Raiment",
            "Runeforged Sacramental Robe",
            "Runeforged Feathered Raiment",
            "Runemastered Tattered Robe",
            "Runemastered Feathered Robe",
            "Runemastered Hexer's Robe",
            "Runemastered Bone Raiment",
            "Runemastered Silk Robe",
            "Runemastered Keth Raiment",
            "Runemastered Votive Raiment",
            "Runemastered Altar Robe",
            "Runemastered Elementalist Robe",
            "Runemastered Scholar's Raiment",
            "Runemastered Havoc Raiment",
            "Runemastered Arcane Raiment",
            "Runeforged Pilgrim Vestments",
            "Runeforged Pelt Mantle",
            "Runeforged Mail Vestments",
            "Runeforged Shaman Mantle",
            "Runeforged Ironclad Vestments",
            "Runeforged Sacrificial Mantle",
            "Runeforged Cleric Vestments",
            "Runeforged Tideseer Mantle",
            "Runeforged Gilded Vestments",
            "Runeforged Venerated Mantle",
            "Runeforged Revered Vestments",
            "Runeforged Corvus Mantle",
            "Runeforged Zenith Vestments",
            "Runeforged Occultist Mantle",
            "Runeforged Plated Vestments",
            "Runeforged Heartcarver Mantle",
            "Runeforged Wolfskin Mantle",
            "Runeforged Conjurer Mantle",
            "Runeforged Death Mantle",
            "Runeforged Seastorm Mantle",
            "Runemastered Pilgrim Vestments",
            "Runemastered Mail Vestments",
            "Runemastered Shaman Mantle",
            "Runemastered Ironclad Vestments",
            "Runemastered Sacrificial Mantle",
            "Runemastered Cleric Vestments",
            "Runemastered Tideseer Mantle",
            "Runemastered Gilded Vestments",
            "Runemastered Revered Vestments",
            "Runemastered Corvus Mantle",
            "Runemastered Ornate Ringmail",
            "Runemastered Ancient Mail",
            "Runeforged Rough Greaves",
            "Runeforged Iron Greaves",
            "Runeforged Bronze Greaves",
            "Runeforged Trimmed Greaves",
            "Runeforged Stone Greaves",
            "Runeforged Reefsteel Greaves",
            "Runeforged Monument Greaves",
            "Runeforged Totemic Greaves",
            "Runeforged Elegant Greaves",
            "Runeforged Carved Greaves",
            "Runeforged Bulwark Greaves",
            "Runeforged Ornate Greaves",
            "Runeforged Vaal Greaves",
            "Runeforged Tasalian Greaves",
            "Runemastered Rough Greaves",
            "Runemastered Iron Greaves",
            "Runemastered Bronze Greaves",
            "Runemastered Trimmed Greaves",
            "Runemastered Stone Greaves",
            "Runeforged Rawhide Boots",
            "Runeforged Laced Boots",
            "Runeforged Embossed Boots",
            "Runeforged Studded Boots",
            "Runeforged Lizardscale Boots",
            "Runeforged Flared Boots",
            "Runeforged Leatherplate Boots",
            "Runeforged Embroidered Boots",
            "Runeforged Serpentscale Boots",
            "Runeforged Cinched Boots",
            "Runeforged Cavalry Boots",
            "Runeforged Dragonscale Boots",
            "Runeforged Drakeskin Boots",
            "Runemastered Laced Boots",
            "Runemastered Embossed Boots",
            "Runemastered Studded Boots",
            "Runemastered Lizardscale Boots",
            "Runemastered Cinched Boots",
            "Runeforged Straw Sandals",
            "Runeforged Wrapped Sandals",
            "Runeforged Lattice Sandals",
            "Runeforged Silk Slippers",
            "Runeforged Feathered Sandals",
            "Runeforged Flax Sandals",
            "Runeforged Studded Sandals",
            "Runeforged Elaborate Sandals",
            "Runeforged Elegant Slippers",
            "Runeforged Dunerunner Sandals",
            "Runeforged Bound Sandals",
            "Runeforged Luxurious Slippers",
            "Runeforged Sandsworn Sandals",
            "Runeforged Sekhema Sandals",
            "Runemastered Straw Sandals",
            "Runemastered Wrapped Sandals",
            "Runemastered Lattice Sandals",
            "Runemastered Silk Slippers",
            "Runemastered Feathered Sandals",
            "Runeforged Mail Sabatons",
            "Runeforged Braced Sabatons",
            "Runeforged Stacked Sabatons",
            "Runeforged Covered Sabatons",
            "Runeforged Flexile Sabatons",
            "Runeforged Bold Sabatons",
            "Runeforged Bastion Sabatons",
            "Runeforged Veteran Sabatons",
            "Runeforged Noble Sabatons",
            "Runeforged Fortress Sabatons",
            "Runeforged Blacksteel Sabatons",
            "Runemastered Mail Sabatons",
            "Runemastered Braced Sabatons",
            "Runemastered Stacked Sabatons",
            "Runemastered Covered Sabatons",
            "Runeforged Padded Leggings",
            "Runeforged Secured Leggings",
            "Runeforged Pelt Leggings",
            "Runeforged Weaver Leggings",
            "Runeforged Gilt Leggings",
            "Runeforged Pious Leggings",
            "Runeforged Shamanistic Leggings",
            "Runeforged Faithful Leggings",
            "Runeforged Apostle Leggings",
            "Runeforged Warlock Leggings",
            "Runeforged Cryptic Leggings",
            "Runemastered Secured Leggings",
            "Runemastered Ancient Leggings",
            "Runeforged Frayed Shoes",
            "Runeforged Threaded Shoes",
            "Runeforged Hunting Shoes",
            "Runeforged Steelpoint Shoes",
            "Runeforged Velour Shoes",
            "Runeforged Bladed Shoes",
            "Runeforged Treerunner Shoes",
            "Runeforged Wanderer Shoes",
            "Runeforged Charmed Shoes",
            "Runeforged Quickslip Shoes",
            "Runeforged Daggerfoot Shoes",
            "Runemastered Threaded Shoes",
            "Runemastered Hunting Shoes",
            "Runemastered Velour Shoes",
            "Runeforged Stocky Mitts",
            "Runeforged Riveted Mitts",
            "Runeforged Tempered Mitts",
            "Runeforged Bolstered Mitts",
            "Runeforged Moulded Mitts",
            "Runeforged Detailed Mitts",
            "Runeforged Titan Mitts",
            "Runeforged Destroyer Mitts",
            "Runeforged Ancient Mitts",
            "Runeforged Feathered Mitts",
            "Runeforged Knightly Mitts",
            "Runeforged Ornate Mitts",
            "Runeforged Vaal Mitts",
            "Runeforged Massive Mitts",
            "Runemastered Stocky Mitts",
            "Runemastered Riveted Mitts",
            "Runemastered Tempered Mitts",
            "Runemastered Bolstered Mitts",
            "Runemastered Moulded Mitts",
            "Runemastered Titan Mitts",
            "Runeforged Suede Bracers",
            "Runeforged Firm Bracers",
            "Runeforged Bound Bracers",
            "Runeforged Sectioned Bracers",
            "Runeforged Spined Bracers",
            "Runeforged Fine Bracers",
            "Runeforged Hardened Bracers",
            "Runeforged Engraved Bracers",
            "Runeforged Refined Bracers",
            "Runeforged Spiked Bracers",
            "Runeforged Stalking Bracers",
            "Runeforged Grand Bracers",
            "Runeforged Barbed Bracers",
            "Runeforged Polished Bracers",
            "Runemastered Suede Bracers",
            "Runemastered Firm Bracers",
            "Runemastered Sectioned Bracers",
            "Runemastered Spined Bracers",
            "Runemastered Fine Bracers",
            "Runeforged Torn Gloves",
            "Runeforged Sombre Gloves",
            "Runeforged Stitched Gloves",
            "Runeforged Jewelled Gloves",
            "Runeforged Intricate Gloves",
            "Runeforged Pauascale Gloves",
            "Runeforged Embroidered Gloves",
            "Runeforged Adorned Gloves",
            "Runeforged Baroque Gloves",
            "Runeforged Gold Gloves",
            "Runeforged Grim Gloves",
            "Runeforged Opulent Gloves",
            "Runeforged Vaal Gloves",
            "Runeforged Sirenscale Gloves",
            "Runemastered Torn Gloves",
            "Runemastered Sombre Gloves",
            "Runemastered Stitched Gloves",
            "Runemastered Jewelled Gloves",
            "Runemastered Intricate Gloves",
            "Runemastered Pauascale Gloves",
            "Runemastered Embroidered Gloves",
            "Runeforged Ringmail Gauntlets",
            "Runeforged Layered Gauntlets",
            "Runeforged Doubled Gauntlets",
            "Runeforged Plate Gauntlets",
            "Runeforged Burnished Gauntlets",
            "Runeforged Ornate Gauntlets",
            "Runeforged Zealot Gauntlets",
            "Runeforged Steelmail Gauntlets",
            "Runeforged Commander Gauntlets",
            "Runeforged Cultist Gauntlets",
            "Runeforged Blacksteel Gauntlets",
            "Runemastered Ringmail Gauntlets",
            "Runemastered Layered Gauntlets",
            "Runemastered Doubled Gauntlets",
            "Runemastered Plate Gauntlets",
            "Runemastered Burnished Gauntlets",
            "Runeforged Rope Cuffs",
            "Runeforged Aged Cuffs",
            "Runeforged Goldcast Cuffs",
            "Runeforged Kalguuran Cuffs",
            "Runeforged Righteous Cuffs",
            "Runeforged Signet Cuffs",
            "Runeforged Ornate Cuffs",
            "Runeforged Bound Cuffs",
            "Runeforged Ancient Cuffs",
            "Runeforged Gleaming Cuffs",
            "Runeforged Adherent Cuffs",
            "Runemastered Rope Cuffs",
            "Runemastered Aged Cuffs",
            "Runemastered Goldcast Cuffs",
            "Runemastered Verisium Cuffs",
            "Runeforged Gauze Wraps",
            "Runeforged Linen Wraps",
            "Runeforged Spiral Wraps",
            "Runeforged Buckled Wraps",
            "Runeforged Furtive Wraps",
            "Runeforged Utility Wraps",
            "Runeforged Adorned Wraps",
            "Runeforged War Wraps",
            "Runeforged Elegant Wraps",
            "Runeforged Vaal Wraps",
            "Runeforged Secured Wraps",
            "Runemastered Linen Wraps",
            "Runemastered Spiral Wraps",
            "Runemastered Buckled Wraps",
            "Runemastered Furtive Wraps",
            "Runemastered Utility Wraps",
            "Runeforged Rusted Greathelm",
            "Runeforged Soldier Greathelm",
            "Runeforged Wrapped Greathelm",
            "Runeforged Spired Greathelm",
            "Runeforged Elite Greathelm",
            "Runeforged Warrior Greathelm",
            "Runeforged Commander Greathelm",
            "Runeforged Fierce Greathelm",
            "Runeforged Sentinel Greathelm",
            "Runeforged Goliath Greathelm",
            "Runeforged Guardian Greathelm",
            "Runeforged Elegant Greathelm",
            "Runeforged Noble Greathelm",
            "Runeforged Warmonger Greathelm",
            "Runeforged Masked Greathelm",
            "Runeforged Paragon Greathelm",
            "Runeforged Imperial Greathelm",
            "Runemastered Rusted Greathelm",
            "Runemastered Soldier Greathelm",
            "Runemastered Wrapped Greathelm",
            "Runemastered Spired Greathelm",
            "Runemastered Elite Greathelm",
            "Runemastered Warrior Greathelm",
            "Runemastered Fierce Greathelm",
            "Runeforged Shabby Hood",
            "Runeforged Felt Cap",
            "Runeforged Lace Hood",
            "Runeforged Swathed Cap",
            "Runeforged Hunter Hood",
            "Runeforged Viper Cap",
            "Runeforged Corsair Cap",
            "Runeforged Leatherbound Hood",
            "Runeforged Velvet Cap",
            "Runeforged Covert Hood",
            "Runeforged Plumed Cap",
            "Runeforged Wrapped Cap",
            "Runeforged Deerstalker Hood",
            "Runeforged Woven Cap",
            "Runeforged Desert Cap",
            "Runeforged Trapper Hood",
            "Runeforged Freebooter Cap",
            "Runemastered Lace Hood",
            "Runemastered Felt Cap",
            "Runemastered Hunter Hood",
            "Runemastered Viper Cap",
            "Runemastered Corsair Cap",
            "Runemastered Leatherbound Hood",
            "Runemastered Velvet Cap",
            "Runemastered Covert Hood",
            "Runemastered Plumed Cap",
            "Runeforged Twig Circlet",
            "Runeforged Wicker Tiara",
            "Runeforged Beaded Circlet",
            "Runeforged Chain Tiara",
            "Runeforged Feathered Tiara",
            "Runeforged Gold Circlet",
            "Runeforged Vermeil Circlet",
            "Runeforged Jade Tiara",
            "Runeforged Noble Circlet",
            "Runeforged Twilight Tiara",
            "Runeforged Magus Tiara",
            "Runeforged Sandsworn Tiara",
            "Runeforged Jungle Tiara",
            "Runeforged Skycrown Tiara",
            "Runeforged Sorcerous Tiara",
            "Runeforged Kamasan Tiara",
            "Runeforged Ancestral Tiara",
            "Runemastered Twig Circlet",
            "Runemastered Wicker Tiara",
            "Runemastered Beaded Circlet",
            "Runemastered Chain Tiara",
            "Runemastered Feathered Tiara",
            "Runemastered Gold Circlet",
            "Runemastered Vermeil Circlet",
            "Runemastered Jade Tiara",
            "Runemastered Twilight Tiara",
            "Runemastered Magus Tiara",
            "Runeforged Brimmed Helm",
            "Runeforged Guarded Helm",
            "Runeforged Visored Helm",
            "Runeforged Cowled Helm",
            "Runeforged Shielded Helm",
            "Runeforged Closed Helm",
            "Runeforged Decorated Helm",
            "Runeforged Gallant Helm",
            "Runeforged Cabalist Helm",
            "Runeforged Gladiatorial Helm",
            "Runeforged Warded Helm",
            "Runeforged Cryptic Helm",
            "Runeforged Champion Helm",
            "Runemastered Brimmed Helm",
            "Runemastered Guarded Helm",
            "Runemastered Visored Helm",
            "Runemastered Cowled Helm",
            "Runemastered Shielded Helm",
            "Runemastered Decorated Helm",
            "Runemastered Ancient Visor",
            "Runeforged Iron Crown",
            "Runeforged Horned Crown",
            "Runeforged Cultist Crown",
            "Runeforged Martyr Crown",
            "Runeforged Heavy Crown",
            "Runeforged Spiritbone Crown",
            "Runeforged Lavish Crown",
            "Runeforged Archon Crown",
            "Runeforged Hallowed Crown",
            "Runeforged Inquisitor Crown",
            "Runeforged Druidic Crown",
            "Runeforged Saintly Crown",
            "Runeforged Divine Crown",
            "Runeforged Cryptic Crown",
            "Runemastered Iron Crown",
            "Runemastered Horned Crown",
            "Runemastered Cultist Crown",
            "Runemastered Martyr Crown",
            "Runemastered Heavy Crown",
            "Runemastered Spiritbone Crown",
            "Runemastered Tenebrous Crown",
            "Runeforged Hewn Mask",
            "Runeforged Face Mask",
            "Runeforged Hooded Mask",
            "Runeforged Veiled Mask",
            "Runeforged Tribal Mask",
            "Runeforged Solid Mask",
            "Runeforged Shaded Mask",
            "Runeforged Death Mask",
            "Runeforged Pariah Mask",
            "Runeforged Avian Mask",
            "Runeforged Brigand Mask",
            "Runeforged Faridun Mask",
            "Runeforged Soaring Mask",
            "Runeforged Grinning Mask",
            "Runemastered Hewn Mask",
            "Runemastered Face Mask",
            "Runemastered Hooded Mask",
            "Runemastered Veiled Mask",
            "Runemastered Tribal Mask",
            "Runemastered Solid Mask",
            "Runemastered Death Mask",
            "Runeforged Leather Buckler",
            "Runeforged Wooden Buckler",
            "Runeforged Plated Buckler",
            "Runeforged Iron Buckler",
            "Runeforged Ridged Buckler",
            "Runeforged Spiked Buckler",
            "Runeforged Ringed Buckler",
            "Runeforged Edged Buckler",
            "Runeforged Laminate Buckler",
            "Runeforged Pearl Buckler",
            "Runeforged Ornate Buckler",
            "Runeforged Array Buckler",
            "Runeforged Aegis Buckler",
            "Runeforged Spikeward Buckler",
            "Runeforged Jingling Buckler",
            "Runeforged Bladeguard Buckler",
            "Runeforged Gutspike Buckler",
            "Runeforged Ancient Buckler",
            "Runeforged Desert Buckler",
            "Runemastered Leather Buckler",
            "Runemastered Wooden Buckler",
            "Runemastered Plated Buckler",
            "Runemastered Iron Buckler",
            "Runemastered Ridged Buckler",
            "Runemastered Spiked Buckler",
            "Runemastered Ornate Buckler",
            "Runemastered Array Buckler",
            "Runeforged Hardwood Targe",
            "Runeforged Pelage Targe",
            "Runeforged Studded Targe",
            "Runeforged Crescent Targe",
            "Runeforged Chiseled Targe",
            "Runeforged Feathered Targe",
            "Runeforged Stratified Targe",
            "Runeforged Carved Targe",
            "Runeforged Mosaic Targe",
            "Runeforged Aureate Targe",
            "Runeforged Grand Targe",
            "Runeforged Polished Targe",
            "Runeforged Stone Targe",
            "Runeforged Avian Targe",
            "Runeforged Mammoth Targe",
            "Runeforged Baroque Targe",
            "Runeforged Soaring Targe",
            "Runeforged Golden Targe",
            "Runemastered Hardwood Targe",
            "Runemastered Crescent Targe",
            "Runemastered Venerable Defender",
            "Runeforged Blazon Crest Shield",
            "Runeforged Sigil Crest Shield",
            "Runeforged Emblem Crest Shield",
            "Runeforged Jingling Crest Shield",
            "Runeforged Sectarian Crest Shield",
            "Runeforged Omen Crest Shield",
            "Runeforged Wayward Crest Shield",
            "Runeforged Seer Crest Shield",
            "Runeforged Stoic Crest Shield",
            "Runeforged Empyreal Crest Shield",
            "Runeforged Deified Crest Shield",
            "Runeforged Dekharan Crest Shield",
            "Runeforged Quartered Crest Shield",
            "Runeforged Glowering Crest Shield",
            "Runeforged Intricate Crest Shield",
            "Runeforged Sekheman Crest Shield",
            "Runeforged Vaal Crest Shield",
            "Runeforged Blacksteel Crest Shield",
            "Runemastered Blazon Crest Shield",
            "Runemastered Sigil Crest Shield",
            "Runemastered Emblem Crest Shield",
            "Runemastered Jingling Crest Shield",
            "Runemastered Omen Crest Shield",
            "Runemastered Intricate Crest Shield",
            "Runeforged Splintered Tower Shield",
            "Runeforged Painted Tower Shield",
            "Runeforged Braced Tower Shield",
            "Runeforged Barricade Tower Shield",
            "Runeforged Effigial Tower Shield",
            "Runeforged Rampart Tower Shield",
            "Runeforged Heraldric Tower Shield",
            "Runeforged Stone Tower Shield",
            "Runeforged Crucible Tower Shield",
            "Runeforged Ancestor Tower Shield",
            "Runeforged Phalanx Tower Shield",
            "Runeforged Defiant Tower Shield",
            "Runeforged Blacksteel Tower Shield",
            "Runeforged Bulwark Tower Shield",
            "Runeforged Noble Tower Shield",
            "Runeforged Goldworked Tower Shield",
            "Runeforged Royal Tower Shield",
            "Runeforged Fortress Tower Shield",
            "Runeforged Vaal Tower Shield",
            "Runeforged Tawhoan Tower Shield",
            "Runemastered Splintered Tower Shield",
            "Runemastered Painted Tower Shield",
            "Runemastered Braced Tower Shield",
            "Runemastered Barricade Tower Shield",
            "Runemastered Rampart Tower Shield",
            "Runemastered Heraldric Tower Shield",
            "Runemastered Blacksteel Tower Shield",
            "Runemastered Vaal Tower Shield",
            "Runemastered Glacial Fortress");

        // The rest of the armour: bases with all three defences, and a few with none. Their Runeforged, Runemastered and Runefather's variants follow their base.
        changes.Add("Armor/Evasion/Energy Shield: Chests", "Grand Regalia");
        changes.Add("Armor/Evasion/Energy Shield: Chests", "Sacrificial Regalia");
        changes.Add("Armor/Evasion/Energy Shield: Chests", "Grasping Mail");

        changes.Add("Armor/Evasion/Energy Shield: Boots", "Grand Cuisses");

        changes.Add("Armor/Evasion/Energy Shield: Gloves", "Grand Manchettes");

        changes.Add("Armor/Evasion/Energy Shield: Helmets", "Grand Visage");

        changes.Add("No defences: Chests", "Garment");

        changes.Add("No defences: Boots", "Featherweight Boots");


        changes.Add("Armor/Evasion/Energy Shield: Chests", "Runeforged Grand Regalia");
        changes.Add("Armor/Evasion/Energy Shield: Chests", "Runemastered Grand Regalia");
        changes.Add("Armor/Evasion/Energy Shield: Chests", "Runeforged Sacrificial Regalia");
        changes.Add("Armor/Evasion/Energy Shield: Chests", "Runemastered Sacrificial Regalia");

        changes.Add("No defences: Chests", "Runeforged Garment");
        changes.Add("No defences: Chests", "Runemastered Garment");

        changes.Add("Armor/Evasion/Energy Shield: Boots", "Runeforged Grand Cuisses");
        changes.Add("Armor/Evasion/Energy Shield: Boots", "Runemastered Grand Cuisses");

        changes.Add("Armor/Evasion/Energy Shield: Gloves", "Runeforged Grand Manchettes");
        changes.Add("Armor/Evasion/Energy Shield: Gloves", "Runemastered Grand Manchettes");


        changes.Add("Armor/Evasion/Energy Shield: Helmets", "Runeforged Grand Visage");
        changes.Add("Armor/Evasion/Energy Shield: Helmets", "Runemastered Grand Visage");

        changes.Add("Armor/Evasion/Energy Shield: Chests", "Runefather's Grasping Mail");

        changes.Add("Evasion/Energy Shield: Gloves", "Runemastered Gauze Wraps");

        changes.Add("Evasion: Helmets", "Runemastered Shabby Hood");

        changes.Add("Armor: Shields", "Runemastered Effigial Tower Shield");
        changes.Add("Armor: Shields", "Runemastered Crucible Tower Shield");

        changes.MarkUndroppable(
            "Runeforged Grand Regalia",
            "Runemastered Grand Regalia",
            "Runeforged Sacrificial Regalia",
            "Runemastered Sacrificial Regalia",
            "Runeforged Garment",
            "Runemastered Garment",
            "Runeforged Grand Cuisses",
            "Runemastered Grand Cuisses",
            "Runeforged Grand Manchettes",
            "Runemastered Grand Manchettes",
            "Runeforged Grand Visage",
            "Runemastered Grand Visage",
            "Runefather's Grasping Mail",
            "Runemastered Gauze Wraps",
            "Runemastered Shabby Hood",
            "Runemastered Effigial Tower Shield",
            "Runemastered Crucible Tower Shield");

        // Related categories next to each other in the picker.
        changes.MoveCategory("Currency (Materials)", after: "Currency (Vaal)");
        changes.MoveCategory("Currency (Misc)", after: "Currency (Materials)");
        changes.MoveCategory("Augments (Legacy)", after: "Augments (Unique)");
        changes.MoveCategory("Demigod", after: "Jewels");
        changes.MoveCategory("Armor/Evasion/Energy Shield: Chests", after: "Evasion/Energy Shield: Boots");
        changes.MoveCategory("Armor/Evasion/Energy Shield: Boots", after: "Armor/Evasion/Energy Shield: Chests");
        changes.MoveCategory("Armor/Evasion/Energy Shield: Gloves", after: "Armor/Evasion/Energy Shield: Boots");
        changes.MoveCategory("Armor/Evasion/Energy Shield: Helmets", after: "Armor/Evasion/Energy Shield: Gloves");
        changes.MoveCategory("No defences: Chests", after: "Armor/Evasion/Energy Shield: Helmets");
        changes.MoveCategory("No defences: Boots", after: "No defences: Chests");

        // The weapons as one run in the picker: one-handed, two-handed, ranged, then the rest.
        string previous = "Lineage Gems (Temple)";
        foreach (string category in new[]
        {
            "Weapons: Daggers", "Weapons: Claws", "Weapons: One-Hand Swords", "Weapons: One-Hand Axes", "Weapons: One-Hand Maces", "Weapons: Flails", "Weapons: Spears", "Weapons: Wands", "Weapons: Sceptres",
            "Weapons: Two-Hand Swords", "Weapons: Two-Hand Axes", "Weapons: Two-Hand Maces", "Weapons: Quarterstaves", "Weapons: Staves",
            "Weapons: Bows", "Weapons: Crossbows", "Weapons: Quivers", "Weapons: Talismans", "Weapons: Traps"
        })
        {
            changes.MoveCategory(category, previous);
            previous = category;
        }
    }
}
