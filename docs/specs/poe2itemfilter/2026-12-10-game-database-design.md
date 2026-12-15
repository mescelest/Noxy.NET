# Magpie: game-data database (step 3 of the modernize spec)

Date: 2026-12-10. Status: built, not yet checked by hand in the running app.

## Intent

A Path of Exile 2 patch adds, renames and removes base types. Today they are C# arrays in `Persistence/Constants`, and a filter stores their names, so after a patch a filter silently keeps names the game no longer knows. As far as we know the game can
reject a whole filter over one unknown base type (not verified). The base types move into a versioned database that remembers what was removed and what replaced it, and the app tells the author which parts of a filter are affected.

## Goals

- Base types come from a SQLite database that ships with the app and is updated by EF Core migrations.
- Adding a patch's changes is writing a short, readable list: add, rename, deprecate (with or without a replacement).
- A removed item is never deleted. A filter that uses it still opens, and the app says so and where.
- A compiled `.filter` holds no removed items.
- The database has room for item classes.

## Non-goals

- No screen for picking item classes, and no class data. That is a later step. (The compiler already writes `Class ==` lines.)
- No templates library, folder management or cleaner JSON (step 4). No presets (step 5).
- No editing of the game data inside the app, and no downloading updates. New data arrives with a new version of the app.

## Anti-goals

- A patch that changes a filter without the author deciding to.
- A compiled block that matches more than the author asked for because its removed items were dropped.
- A change in compiler output for a filter with no removed items.

## Constraints

The repository rules in `CLAUDE.md` and memory apply (see the modernize spec's Constraints). Pre-production: no fallbacks or compatibility shims. The screens keep depending on an `Application` interface, not on EF.

## Approaches considered

SQLite with a migration per game version was already decided in the roadmap. The open choice was how a patch's migration is written:

- **A. A hand-written change list per patch** (chosen by the author). Reads like patch notes, and deprecating is the natural operation, so nothing is deleted by accident. Cost: the full current list is only visible in the database.
- **B. One master list in code, EF generates the migration.** The whole list is visible, but deleting a line deletes the row unless one remembers to flag it.
- **C. A JSON file per patch, loaded by a migration.** Easy to generate from a script; typos only show when it runs, and it is one more format.

## Design

### Data

One table of **terms**: stable ID, kind (base type now, item class later), name, picker category, order within the category, and for removed ones the patch that removed it and an optional "replaced by" term.

A change list looks roughly like this (names are the builder's):

```csharp
// Patch 0.5
Add("Weapons: Bows", "Storm Bow");
Rename("Crude Bow", "Rough Bow");
Deprecate("Old Bow", patch: "0.5", replacedBy: "Warden Bow");
```

A change that names a term that does not exist is an error that a test catches, not something skipped.

The first migration holds everything that is in `Persistence/Constants` today, in the same categories and order. The constants are then deleted. Three names are listed twice today (Olroth's Conviction, Olroth's Hubris, Styrn's Ferocity); the picker must show
what
it shows now unless they are plain copy-paste duplicates.

The app creates or updates the database in its data folder at start. The database holds no user data, so it can always be rebuilt.

### What a filter stores

A block refers to base types by stable ID, not by name (roadmap decision), so a rename needs nothing from the user: the same item simply shows and compiles under its new name. The ID is a `Guid` (decided with the author), made with the existing
`ToDeterministicGuid()` (`Shared/Noxy.NET.Shared/Extensions/StringExtensions.cs`) from the kind and the name the item first had, and never changed afterwards. So a change list never spells out an ID.

If a name is reused for a new item after the old one was renamed, both would get the same ID. The change list then has to give the new one a different input, and a test fails on a clash until it does (Claude's call). A readable string ID (`crude-bow`) was
considered: easier to read in the JSON, but wrong-looking after a rename and unlike every other ID in the app.

An ID that the database does not know is treated like a removed item without a replacement, with a tooltip saying it is not in the game data (Claude's call).

### What the author sees

- **Sidebar:** under the filter name, "⚠ n outdated items" when there are any; clicking it opens the first affected block. The affected groups and blocks carry a ⚠ marker.
- **Base type chips:** a removed item reads `⚠ Old Bow ✕`. The tooltip says "Old Bow was replaced by Warden Bow in patch 0.5." or "Old Bow was removed from the game in patch 0.5."
- **Picker:** a removed item is highlighted with the same tooltip. It is listed only if the block already uses it, so it cannot be picked anew. If it has a replacement, a **Swap** button replaces it in this block; like the rest of the picker, nothing changes
  until Apply.
- If a replacement was itself removed later, the tooltip and Swap point at the newest one (Claude's call).

### Compiling

Removed items are left out of the `BaseType` line. A block that had base types and has none left is skipped entirely, because without the line it would match everything (Claude's proposal, shown to the author). After "Compile and save" a warning toast says how
many
items and blocks were left out, if any (the toast: the author's idea). The saved filter itself is not changed.

### Tests

- The first migration gives the same categories, names and order as today's constants.
- Add, rename and deprecate, including a chain of replacements and a change that names a missing term.
- Compiler: removed items left out; an emptied block skipped; existing golden output unchanged.
- The database migrates from empty.

## Left to the builder

Table and class names, how the change list is expressed in C#, how the compiler is handed the catalog while Domain stays free of I/O, and the exact styling of the markers (existing variables only).

## Existing files

Saved filters and templates store names today. The author's own files in `Data/LewdFilter` (git-ignored, eight of them) are converted to IDs once, as part of this work (decided with the author). The app itself gets no code that reads the old format. A name in
those files that is not in the database is reported to the author, not dropped.

## Built

2026-12-10.

- `Domain`: `GameData`, `GameTerm`, `GameCategory`; `FilterBlock.BaseTypeList` holds `BaseType` models (name, notice, replacement), and a filter file holds only their IDs (`BaseTypeJsonConverter` in `Storage`; changed after the first build, the author's call);
  `FilterCompilerService.Compile(filter)` returns the text and what was left out.
- `Persistence`: `GameDataContext` (`Terms`, `Categories`, `CategoryTerms`), the `Initial` and `BaseTypes` migrations (1346 entries), patches as `GameDataMigration` with `GameDataChangeList`, checked by `GameDataLedger` in the tests. `BaseTypeCatalog` builds
  the file on first use, rebuilds a damaged one and clears a migration lock left by an interrupted start. The constants are gone.
- Screens: warning link in the sidebar, markers on groups and blocks, outdated chips and picker rows with tooltips, Swap, and a warning toast after compiling.
- The author's eight files in `Data/LewdFilter` are converted; the originals are in `Data/LewdFilter/before-ids/`.
- How to add a patch: `Noxy.NET.PoE2ItemFilter/README.md`.

### Patch 1.0.0 (2026-12-15)

- `Patch100` adds 1332 base types from the item lists on poe2db.tw, plus new categories (daggers, claws, swords, axes, flails, traps, Demigod, Legacy augments, currency materials and misc). Also all-three-defence and no-defence armour. Not added: waystones (filtered by tier) and Fists of Stone (it only exists on the character, never as an item).
- `MoveCategory(category, after)`: a new category goes last, so a patch moves it next to its relatives. `Patch100` puts all weapons in one run.
- `MarkUndroppable(names)` and the `IsDroppable` column on terms (migration `TermIsDroppable`): for items that exist but that the environment never drops: Legacy augments, Runeforged and Runemastered variants and the four Chaotic omens. Deprecated is for what the game no longer knows; these are still matched, with no warning. The picker hides them, with the categories that are left empty, while "Hide items that do not drop" is ticked (the default), unless the block already uses one.

**Minor issues left.** A database unreadable for another reason than `SqliteException` is not rebuilt, and the app fails until `gamedata.db` is deleted. Two instances starting at once could both migrate. The README does not say a new migration id must sort
after all earlier ones.
