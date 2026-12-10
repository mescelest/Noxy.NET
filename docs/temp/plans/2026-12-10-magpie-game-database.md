# Magpie game-data database Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Move Magpie's base types into a SQLite database updated by patch migrations, have filters refer to them by Guid, and show where a filter uses removed items.

**Architecture:** `Domain` gets a read-only `GameData` object (terms and picker categories) that answers every question about outdated items; `Persistence` builds it from a SQLite file that EF migrations create and fill, where each game patch is a migration holding a readable change list. The screens and the compiler only see `GameData`.

**Tech Stack:** .NET 10, EF Core 10.0.15 with SQLite, MAUI Blazor Hybrid, Fluxor, xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-10-game-database-design.md`

## Global Constraints

- Never commit; `git add` new files, `git mv` moves. No `rm`: name every file to be deleted to the user as its own step, then delete.
- Projects: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.{Domain,Application,Persistence,Storage,Presentation,WindowsApp}`; tests in `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/`. Below, `Domain/…` etc. mean these projects.
- A term's ID is `$"{kind}:{idSource ?? name}".ToDeterministicGuid()` (from `Noxy.NET.Extensions`, project `Shared/Noxy.NET.Shared`), e.g. `"BaseType:Crude Bow"`. It never changes afterwards.
- A removed term is never deleted. No code reads the old name-based file format. No class data and no class picker.
- Compiler output for a filter with no outdated items is unchanged: the golden files in `PoE2ItemFilter/Golden` are never regenerated in this plan.
- Tooltip copy, exactly: `{name} was replaced by {replacement} in patch {patch}.` / `{name} was removed from the game in patch {patch}.` / `This item is not in the game data.`
- Razor and CSS: no ternaries or `&&` in markup; no new CSS variable without asking; no literal sizes or colours; use the skill `blazor-scoped-css` before writing any `*.razor.css`; fixed row heights; buttons set `Appearance`; one class per file unless the types are closely related; switches list every case; `EditorRequired` for required parameters; no `Async` suffix without a sync twin.
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest` (`-- -class "*Name"` filters). Host build: from the scratchpad folder `sdk10` (a `global.json` pinning 10.0.404, create it if missing, never in the repo): `dotnet build <abs csproj> -f net10.0-windows10.0.19041.0 -p:OutDir=<scratchpad>\magpie\`.

## Review Focus

1. A database file that is damaged or half-written (app closed during first start): the app rebuilds it and starts. (Test in Task 2.)
2. Starting a second time, with the database already there: nothing is inserted twice. (Task 2.)
3. A block with `Class` entries whose base types are all removed: the block is still skipped, because `Class` alone matches more than was asked. (Task 3.)
4. A replacement chain that loops or ends in a removed item: no hang, and the tooltip says "removed", with no Swap. (Task 1.)
5. Swapping to a replacement the block already holds: the block ends with it once. (Task 4.)

---

### Task 1: `GameData` in Domain

**Files:**
- Create: `Domain/Enums/GameTermKindEnum.cs`, `Domain/Models/GameTerm.cs`, `Domain/Models/GameCategory.cs`, `Domain/Models/GameData.cs`
- Test: `PoE2ItemFilter/GameDataTest.cs`

**Interfaces — Produces:**
```csharp
public enum GameTermKindEnum { BaseType, ItemClass }
public sealed record GameTerm(Guid ID, GameTermKindEnum Kind, string Name, string? RemovedInPatch = null, Guid? ReplacedByID = null);
public sealed record GameCategory(string Name, IReadOnlyList<Guid> TermIDList);
public sealed class GameData(IEnumerable<GameTerm> termList, IReadOnlyList<GameCategory> categoryList)
{
    public IReadOnlyList<GameCategory> CategoryList { get; }
    public GameTerm? Find(Guid id);
    public bool IsOutdated(Guid id);           // unknown, or RemovedInPatch set
    public string NameOf(Guid id);             // "Unknown item" when unknown
    public GameTerm? ReplacementOf(Guid id);   // end of the ReplacedByID chain if it is a current term, else null
    public string? NoticeOf(Guid id);          // null for a current term, else the tooltip copy
}
```
`NoticeOf` for a chain names the newest replacement and the patch that removed *this* term.

- [ ] **Step 1: Write `GameDataTest`** with a fixture of: current `Warden Bow`; `Old Bow` removed in "0.5" replaced by `Warden Bow`; `Older Bow` removed in "0.4" replaced by `Old Bow`; `Relic` removed in "0.5"; two terms `A`, `B` removed and replacing each other. Assert:
  - `IsOutdated`: false for Warden Bow, true for Old Bow, true for `Guid.NewGuid()`.
  - `ReplacementOf(OlderBow).Name == "Warden Bow"`; `ReplacementOf(Relic)`, `ReplacementOf(A)`, `ReplacementOf(WardenBow)` are null.
  - `NoticeOf(OlderBow) == "Older Bow was replaced by Warden Bow in patch 0.4."`; `NoticeOf(Relic) == "Relic was removed from the game in patch 0.5."`; `NoticeOf(A) == "A was removed from the game in patch 0.5."`; unknown → `"This item is not in the game data."`; `NoticeOf(WardenBow)` null.
- [ ] **Step 2: Run** `-- -class "*GameDataTest"`; expect compile failure.
- [ ] **Step 3: Implement.** Guard the chain walk with a visited set.
- [ ] **Step 4: Run the suite;** all pass. Stage.

### Task 2: The database

**Files:**
- Modify: `Persistence/*.csproj` (EF packages exactly as in `Noxy.NET.MediaPlayer.Persistence.csproj`, without `Hosting.Abstractions`; reference `Noxy.NET.Shared`), `Application/Interfaces/IBaseTypeCatalog.cs`, `Persistence/BaseTypeCatalog.cs`, `WindowsApp/MauiProgram.cs`, `WindowsApp/AppConstants.cs`
- Create: `Persistence/GameDataContext.cs`, `GameDataContextFactory.cs` (design time), `Tables/TableTerm.cs`, `TableCategory.cs`, `TableCategoryTerm.cs`, `Changes/GameDataChange.cs` (the change records), `Changes/GameDataChangeList.cs`, `Changes/GameDataLedger.cs`, `Changes/GameDataMigration.cs`, `Migrations/*_Initial.cs` (generated), `Migrations/20261210000001_BaseTypes.cs`
- Test: `PoE2ItemFilter/GameDataLedgerTest.cs`, `PoE2ItemFilter/GameDatabaseTest.cs`

**Interfaces — Produces:**
```csharp
public interface IBaseTypeCatalog { GameData Data { get; } IReadOnlyDictionary<string, IReadOnlyList<string>> BaseTypes { get; } } // BaseTypes goes in Task 3
public class BaseTypeCatalog(string pathDatabase) : IBaseTypeCatalog   // migrates and loads once, on first use

public sealed class GameDataChangeList
{
    public void Add(string category, string name, string? idSource = null);
    public void Rename(string name, string nameNew);
    public void Deprecate(string name, string patch, string? replacedBy = null);
    public IReadOnlyList<GameDataChange> ChangeList { get; }
}
public abstract class GameDataMigration : Migration { protected internal abstract void Describe(GameDataChangeList changes); } // Up() turns the changes into SQL; Down() throws NotSupportedException
public sealed class GameDataLedger { public void Apply(GameDataChange change); public GameData ToGameData(); } // the changes in memory; throws InvalidOperationException on a bad one
```

**Rules:**
- Tables: `Terms(ID, Kind, Name, RemovedInPatch?, ReplacedByID?)`, `Categories(Name PK, Position)`, `CategoryTerms(CategoryName, TermID, Position, PK(CategoryName, TermID))`. A new category goes last; a term added goes last in its category.
- `Add` of a name that is already current puts that same term in a further category (three names are in two categories today). `Add` of it to a category it is in already is an error.
- `Rename`, `Deprecate` and `replacedBy` find the *current* term of that name; none is an error. `Add` whose ID belongs to a term with another name or a removed one is an error (fix: pass `idSource`).
- SQL: escape `'` as `''`; write Guids as `id.ToString().ToUpperInvariant()` (how EF reads them in SQLite).
- `BaseTypeCatalog`: connection with `Pooling=False`; on `SqliteException` while migrating or loading, delete the file and try once more.
- Database path in the host: `Path.Combine(FileSystem.AppDataDirectory, AppConstants.FileGameData)`, `FileGameData = "gamedata.db"`.

- [ ] **Step 1: Write `GameDataLedgerTest`:** `Add_GivesTheIdFromKindAndName` (`ID == "BaseType:Storm Bow".ToDeterministicGuid()`); `Add_SameNameInAnotherCategory_IsOneTerm`; `Add_SameNameInSameCategory_Throws`; `Rename_KeepsTheId`; `Deprecate_KeepsTheTermAndSetsReplacement`; `Deprecate_MissingName_Throws`; `Deprecate_MissingReplacement_Throws`; `Add_ReusedName_ThrowsWithoutIdSource_AndWorksWithIt`; `EveryMigration_ReplaysCleanly` (instantiate every `GameDataMigration` in the Persistence assembly, order by `[Migration]` id, apply all; no exception).
- [ ] **Step 2: Run, expect failure. Step 3: Implement** the change list and ledger. Run, expect pass.
- [ ] **Step 4: Create the context and generate the schema migration:** `dotnet ef migrations add Initial --project Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.Persistence` (global tool).
- [ ] **Step 5: Generate `20261210000001_BaseTypes.cs`** with a throwaway script in the scratchpad that walks `BaseTypeConstants.BaseTypes` and writes one `changes.Add("category", "name");` per entry, in order. The class is hand-style: `[DbContext(typeof(GameDataContext))] [Migration("20261210000001_BaseTypes")]`. Check the generated `Initial` timestamp sorts before it; rename the data migration's id if not.
- [ ] **Step 6: Write `GameDatabaseTest`** (temp folder per test):
  - `NewDatabase_HoldsTheConstants`: for `new BaseTypeCatalog(path).Data`, category names equal `BaseTypeConstants.BaseTypes.Keys` in order, and for each category `TermIDList.Select(Data.NameOf)` equals the constant list.
  - `SecondStart_AddsNothing`: two catalogs on one path give the same counts.
  - `DamagedFile_IsRebuilt`: write `"not a database"` to the path; `Data.CategoryList` is not empty.
  - `PatchSql_MatchesTheLedger`: migrate, then run the SQL of a test-only change list (add a name with an apostrophe, rename it, deprecate another with a replacement) through the same translation `Up()` uses; the loaded terms equal the ledger's.
- [ ] **Step 7: Implement `GameDataMigration` and `BaseTypeCatalog.Data`; register in `MauiProgram`** as `AddSingleton<IBaseTypeCatalog>(_ => new BaseTypeCatalog(path))`. Update `BaseTypeCatalogTest` for the new constructor.
- [ ] **Step 8: Run the suite and the host build;** pass, 0 errors. Stage.

### Task 3: Filters refer to IDs

**Files:**
- Modify: `Domain/Models/FilterBlock.cs`, `Domain/Services/FilterCompilerService.cs`, `Presentation/Models/BaseTypeDraft.cs`, `Presentation/Features/FilterFeatureEffects.cs`, `Application/Interfaces/IBaseTypeCatalog.cs`, `Persistence/BaseTypeCatalog.cs`, `WindowsApp/Components/Inspector/{BaseTypePicker,BlockBaseTypes}.razor`
- Create: `Domain/Models/FilterCompileResult.cs`
- Modify (tests): `FilterCompilerTest.cs`, `BaseTypeDraftTest.cs`, `BaseTypeCatalogTest.cs`, `FilterFeatureEffectsTest.cs`, `Resources/*.json`, any other test that puts a string in `BaseTypeList`
- Delete: `Persistence/Constants/*.cs`

**Interfaces — Produces:**
```csharp
public HashSet<Guid> BaseTypeList { get; init; }                       // FilterBlock
public sealed record FilterCompileResult(string Text, int ItemsLeftOut, int BlocksSkipped);
public FilterCompileResult Compile(Filter filter, GameData data);      // FilterCompilerService
public interface IBaseTypeCatalog { GameData Data { get; } }
// BaseTypeDraft
public BaseTypeDraft(IEnumerable<Guid> selected);
public HashSet<Guid> Selected { get; }
public bool IsSelected(Guid id); public int CountSelected(IEnumerable<Guid> idList);
public void Toggle(Guid id, bool isSelected); public void SetAll(IEnumerable<Guid> idList, bool isSelected);
public IReadOnlyList<GameCategory> Filter(GameData data);
```
`Filter` returns categories with the terms whose name contains the search; an outdated term is listed only if it was selected when the draft was made; unknown IDs from that selection go in a last category named `Unknown`; empty categories are left out. `ItemsLeftOut` counts distinct IDs.

- [ ] **Step 1: Convert the four test resources** to IDs with a throwaway script (for each string in every `BaseTypeList.$values`, replace it with `"BaseType:{name}".ToDeterministicGuid()`, keeping order). The script lists any name that `GameData` does not know; if there is one, stop and ask the user.
- [ ] **Step 2: Write the new tests.** In `FilterCompilerTest`: golden tests pass `new BaseTypeCatalog(temp).Data` and compare `.Text` (golden files untouched; `EveryRuleKind` adds the IDs of Divine Orb and Hinekora's Lock). Plus, with a hand-built `GameData`: `Compile_LeavesOutRemovedItems` (`Text` contains `BaseType == "Warden Bow"` and not `Old Bow`; `ItemsLeftOut == 1`); `Compile_BlockWithOnlyRemovedItems_IsSkipped` (no `Show` for it, `BlocksSkipped == 1`); `Compile_SkipsItEvenWithClasses`; `Compile_BlockWithoutBaseTypes_IsKept`; `Compile_RenamedItem_UsesTheNewName`. In `BaseTypeDraftTest`: port the existing cases to IDs and add `Filter_HidesOutdatedItemsNotSelected`, `Filter_KeepsASelectedOutdatedItemAfterUnchecking`, `Filter_ListsUnknownIdsLast`.
- [ ] **Step 3: Run, expect compile failure. Step 4: Implement.** The effect passes `catalog.Data` (inject `IBaseTypeCatalog` into `FilterFeatureEffects`). The picker iterates `GameCategory`; chips are ordered by `Data.NameOf`.
- [ ] **Step 5: Delete the constants** (name the eleven files to the user first), drop `BaseTypes` from the interface, and replace `NewDatabase_HoldsTheConstants` with the size test: `BaseTypeCatalogTest`'s expected dictionary checked against `Data.CategoryList`.
- [ ] **Step 6: Run the suite and the host build;** pass, 0 errors, `git status` shows no golden file changed. Stage.

### Task 4: Showing outdated items

**Files:**
- Modify: `Domain/Models/{FilterBlock,FilterGroup,Filter}.cs`, `Presentation/Models/BaseTypeDraft.cs`, `WindowsApp/Components/Inspector/{BaseTypeChip,BlockBaseTypes,BaseTypePicker}.razor(.css)`, `Components/Groups/BlockRow.razor(.css)`, `Components/Layouts/FilterSidebar.razor(.css)`
- Test: `PoE2ItemFilter/OutdatedItemTest.cs`, `BaseTypeDraftTest.cs`

**Interfaces — Produces:**
```csharp
public int OutdatedCount(GameData data);       // FilterBlock; FilterGroup and Filter count distinct IDs across their blocks
public (Guid GroupID, Guid BlockID)? FirstOutdated(GameData data);   // Filter
public void Swap(Guid id, GameData data);      // BaseTypeDraft: replaces id with ReplacementOf(id); does nothing without one
```

- [ ] **Step 1: Write tests:** counts (0 for a clean filter; the same removed item in two blocks counts 1 for the filter); `FirstOutdated` follows group then block order and is null when clean; `Swap_ReplacesTheItem`; `Swap_ToAnItemAlreadySelected_KeepsItOnce`; `Swap_WithoutReplacement_ChangesNothing`.
- [ ] **Step 2: Run, expect failure. Step 3: Implement.**
- [ ] **Step 4: UI.** All use `MaterialIcon Icon="warning"` and the shared theme's warning colour, and `title` for tooltips (there is no shared tooltip component).
  - `BaseTypeChip`: new parameter `string? Notice`; when set, the icon before the text, `data-outdated`, and `title="@Notice"`.
  - Picker row: icon, highlight and the notice as title; a Ghost **Swap** button when there is a replacement. Row height stays as the others.
  - `BlockRow` and the group and block rows in `FilterSidebar`: the icon when `OutdatedCount > 0`.
  - `FilterSidebar`, under the filter name: a link "⚠ n outdated items" (`CountText.Of(n, "outdated item")`, icon instead of the character) to `FilterLocation.BlockPath` of `FirstOutdated`; absent when 0.
- [ ] **Step 5: Run the suite (includes `StyleRuleTest`) and the host build.** Stage.

### Task 5: Say what compiling left out

**Files:**
- Modify: `Presentation/Features/FilterFeatureEffects.cs`, `Presentation/*.csproj` (reference `Noxy.NET.Shared.UI` if it does not already), `WindowsApp/Components/Layouts/MainLayout.razor` (add `<ToastRenderer/>`, as the media player's `MainLayout` does), `WindowsApp/wwwroot/css/variables.css` (`--toast-offset-bottom` includes the media player's player bar, which Magpie does not have: drop that part)
- Create: `Noxy.NET.Test.UnitTest/PoE2ItemFilter/Fakes/FakeToastService.cs` (only if the test project has no `IToastService` fake already)
- Test: `FilterFeatureEffectsTest.cs`, `PresentationRegistrationTest.cs`

**Interfaces:**
- Consumes: `FilterCompileResult` (Task 3); `IToastService.ShowWarning(string message)` from `Noxy.NET.Shared.UI.Interfaces`, injected into `FilterFeatureEffects`. Check that `AddNoxyNETUICommonServices` registers it; if not, call `AddNoxyNETUIToastService`.

Toast copy: `Left out of the compiled filter: 2 items, 1 block.` (use `CountText`; the block part only when blocks were skipped). No toast when nothing was left out or the save dialog was cancelled.

- [ ] **Step 1: Write tests:** a successful save with 2 items and 1 skipped block raises exactly that warning; 1 item and no skipped block gives `Left out of the compiled filter: 1 item.`; a clean filter raises none; a cancelled save raises none.
- [ ] **Step 2: Run, expect failure. Step 3: Implement. Step 4: Suite and host build.** Stage.

### Task 6: Convert the author's files, document, hand check

**Files:**
- Modify: `Data/LewdFilter/*.json` (git-ignored), `Noxy.NET.PoE2ItemFilter/README.md`, the spec ("Built" section), `docs/specs/poe2itemfilter/2026-12-09-modernize-and-windows-app-design.md` (status line)

- [ ] **Step 1: Copy the eight files to `Data/LewdFilter/before-ids/`** (they are not in git, so this is the only backup).
- [ ] **Step 2: Run the conversion script from Task 3 on them.** A name the database does not know is still converted (it then shows as unknown) and is listed to the user by file and name.
- [ ] **Step 3: Check** each converted file with `FilterStore.DeserializeGroup` (or `DeserializeFilter`): not null, and the number of base types equals the original's.
- [ ] **Step 4: README:** "Updating the game data": add a migration file deriving from `GameDataMigration` (copy-pasteable example with `Add`, `Rename`, `Deprecate`, and the `[DbContext]`/`[Migration]` attributes), then run the tests. **Spec:** "Built" section.
- [ ] **Step 5: Final suite and host build. Report the hand check:** the app starts and the picker looks as before; a converted file imports with all its base types; compile and save. To see the warnings (nothing is removed yet): close the app, in `gamedata.db` set `RemovedInPatch = '0.5'` (and optionally `ReplacedByID`) on a term a block uses, reopen; check sidebar count and link, markers, chip tooltip, Swap with Apply and Cancel, the toast after saving; delete `gamedata.db` to reset.
