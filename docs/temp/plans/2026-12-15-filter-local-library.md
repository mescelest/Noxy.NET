# Item filter local library Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Colors, blocks and groups become library items that belong to the user. A filter becomes a name plus an ordered list of group references. Everything works locally, with no server. This is build step 1 of the spec.

**Architecture:** A `Library` record in the domain holds colors, blocks, groups and filters, all with their existing IDs. A group holds block IDs, a block's color rules hold color IDs, a filter holds group references. The compiler resolves them through the library. `LibraryStore` writes one JSON file in the app data folder. One Fluxor feature, `Library`, replaces `FilterState`. Old filter, group and block files are read by a legacy reader and turned into library items.

**Tech Stack:** .NET 11, Fluxor 6.11.0, System.Text.Json (`ReferenceHandler.Preserve`), MAUI Blazor (Windows), xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-15-library-and-server-design.md`

## Global Constraints

- **Correction to the spec's assumption:** a block's color rule holds the whole `FilterColor` as its value (`FilterRule<FilterColor?>`), not an ID. Only the UI resolves by ID (`Filter.TryGetColor`). Task 2 changes the rule to hold the color's ID. This is the largest change to existing file shapes.
- A filter, group or block file that loaded before still loads, and compiles to the same text. Task 1 pins this before anything changes.
- Never declare a serialized property as `ImmutableList<T>` or another immutable collection type: saved files would not load. Models stay immutable behind `IReadOnlyList` with an `init` that copies, as `Filter` does today.
- The state keeps the same instance when an edit changes nothing (`WithX` returns `this`).
- Never commit. End each task with `git add` of the files it touched, by name. The working tree holds unrelated uncommitted work (media player, game data): leave it alone.
- Move files with `git mv`.
- Switches list every case. Parameters are `[EditorRequired]`, not `required`. No ternaries, `&&` or argument lambdas in Razor markup: they become properties and handler methods. Routed pages carry no CSS or JS; they put reusable components on the page.
- Use framework features before custom code (`[Required]` and the like).
- Unit tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -namespace "Noxy.NET.Test.PoE2ItemFilter"` (`dotnet test` is refused). One class: `-- -class "*LibraryTest"`.
- App build (the app may be running): `dotnet build Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp -f net11.0-windows10.0.19041.0 -p:OutDir=<scratchpad>/magpie/`. Expected: `0 Error(s)`.
- The components under `WindowsApp/Components` are not listed one by one here. Each task that changes a state shape says which to find: use Grep for the type before editing, and fix every use.

## Review Focus

- A filter file from before this plan, with two filters sharing no IDs, imports with every color resolved, and compiles to the same text. (Tasks 1, 4)
- Deleting a color in use: the blocks lose it, compile still passes, and restoring from the trash brings the links back. (Task 6)
- A group used in two filters, edited once: both compile with the change. (Task 3)
- `library.json` is replaced atomically: a crash while writing never leaves half a file. (Task 5)
- A missing item (hand-edited file) is a compile error that names it, never an exception. (Task 3)

---

### Task 1: Pin what files load and compile to today

**Files:**
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/FilterFileCompatibilityTest.cs`
- Create: `.../PoE2ItemFilter/Resources/{Filter,Group,Block}EveryRule.json`, `.../Golden/FilterEveryRule.filter`

No app code changes: these tests describe the code as it is, and every later task keeps them green (through the legacy reader).

- [ ] **Step 1:** Check whether `Resources/` and `Golden/` from the earlier compatibility test (plan `2026-12-14-filter-fluxor-cleanup.md`, Task 1) already exist. If they do, reuse those files and skip to Step 3.
- [ ] **Step 2:** Otherwise write them: a filter with two groups of two blocks, every keyword `FilterRule.FromKeyword` accepts with a non-default value, color lists in the order Border, Text, Background with two colors each, one `Text` color used by two rules, a base type the game data does not know, an outdated one, a `Hide` block, a group with an empty name. Record the compiled text into `Golden/FilterEveryRule.filter`.
- [ ] **Step 3:** Add `[Fact] public void Legacy_Filter_Compiles_AsBefore()`. For now it loads the resource with `FilterStore.DeserializeFilter` and compares `FilterCompilerService.Compile` to the golden text. Task 4 changes its first half to go through the legacy reader and the library; the golden text never changes.
- [ ] **Step 4:** Run the item filter namespace. Expected: pass. `git add` the files.

---

### Task 2: Domain: library items and references

**Files:**
- Create: `Domain/Models/Library.cs`, `LibraryGroup.cs`, `FilterGroupRef.cs`, `ItemOrigin.cs`, `ItemPublishLink.cs`, `TrashEntry.cs`
- Modify: `Domain/Models/Filter.cs`, `FilterGroup.cs` (becomes `LibraryGroup`), `FilterRule.cs`, `FilterBlock.cs`, `FilterColor.cs`
- Test: `PoE2ItemFilter/LibraryTest.cs`

**Interfaces:**
- Produces: `Library` with `ColorCollection` (type to colors, the same shape as `CustomColorCollection`), `BlockList`, `GroupList`, `FilterList`, `TrashList`; `LibraryGroup { ID, Name, BlockIDList }`; `FilterGroupRef { GroupID, IsEnabled }`; `Filter { ID, Name, GroupRefList }`; `ItemOrigin { OnlineID, Version }` and `ItemPublishLink { OnlineID, Version }`, both `null` for now and not read by anything yet; `FilterRule<FilterColorRef?>` where `FilterColorRef(Guid ColorID)`.
- Consumes: `FilterEntity.ID`.

- [ ] **Step 1: Write the tests** (they fail until the models exist)

```csharp
[Fact] public void Library_WithBlock_KeepsTheInstanceWhenNothingChanges()
[Fact] public void Library_WithoutColor_ClearsTheRuleInEveryBlockThatUsedIt()
[Fact] public void Library_WithoutBlock_RemovesItFromEveryGroup()
[Fact] public void Library_WithoutGroup_RemovesItFromEveryFilter()
[Fact] public void Library_Usage_ListsTheDependants()   // color -> blocks, block -> groups, group -> filters
[Fact] public void Library_TrashedItem_RestoresItsLinks()
```

- [ ] **Step 2: Implement.** `Library` has `With…`/`Without…` methods in the style of `Filter.WithGroup`. `Without…` records the removed item and the IDs that referenced it in a `TrashEntry` (kind, the item, the referencing IDs and their positions), so `Restore(entryID)` puts the links back. `Usage` is `IReadOnlyList<Guid> UsedBy(kind, id)`; it is a method on `Library`, not a stored list.
- [ ] **Step 3:** Color rules hold `FilterColorRef`. `FilterBlock.WithColor` takes a `FilterColor?` and stores its ID. `FilterColor` keeps its fields. Keep `[JsonDerivedType]` names stable, with a new discriminator for the ref rule; the legacy reader (Task 4) is what reads the old `FilterColor` rule.
- [ ] **Step 4:** `Library` and the models serialize with `System.Text.Json` as the others do. Add a round-trip test under `ReferenceHandler.Preserve`, with a block used in two groups.
- [ ] **Step 5:** Run the namespace. Task 1's test still passes (nothing reads the new models yet). `git add`.

---

### Task 3: Compile through the library

**Files:**
- Modify: `Domain/Services/FilterCompilerService.cs`, `Domain/Models/FilterCompileResult.cs`
- Test: `PoE2ItemFilter/FilterCompilerTest.cs` (existing; extend)

**Interfaces:**
- Consumes: `Library`, `Filter` (Task 2).
- Produces: `FilterCompilerService.Compile(Library library, Guid filterID)` and the old `Compile(Filter)` is removed once Task 4 moves the tests.

- [ ] **Step 1: Write the tests**

```csharp
[Fact] public void Compile_ResolvesGroupsBlocksAndColors()
[Fact] public void Compile_SkipsDisabledGroups()
[Fact] public void Compile_MissingBlock_IsAnErrorThatNamesIt()
[Fact] public void Compile_MissingColor_IsAnErrorThatNamesIt()
[Fact] public void Compile_TwoFilters_SameGroup_BothSeeTheEdit()
```

- [ ] **Step 2: Implement.** Resolve in order: the filter, its enabled groups, each group's blocks, each block's color rules. A missing item adds an error to the result (the result type already carries errors; follow how it reports a bad rule today) and the rest still compiles. No throw.
- [ ] **Step 3:** Run. `git add`.

---

### Task 4: Legacy reader and migration

**Files:**
- Create: `Storage/LegacyFilterReader.cs`, `Domain/Models/LibraryExport.cs`
- Modify: `Application/Interfaces/IFilterStore.cs`, `Storage/FilterStore.cs`
- Test: `PoE2ItemFilter/LegacyFilterReaderTest.cs`, `FilterFileCompatibilityTest.cs`

**Interfaces:**
- Produces: `IFilterStore.ReadFilterFile(string json) -> LibraryExport?`. A `LibraryExport` is the closure of an item: colors, blocks, groups and, for a filter, the filter. It reads the old filter, group and block files and the new export. `IFilterStore.SerializeExport(LibraryExport)`.

- [ ] **Step 1: Write the tests**

```csharp
[Fact] public void OldFilterFile_BecomesLibraryItems_WithTheSameIDs()
[Fact] public void OldGroupFile_ColorList_BecomesLibraryColors()
[Fact] public void OldBlockFile_BecomesALibraryBlock()
[Fact] public void OldFile_RuleColor_BecomesARefToTheLibraryColor()
[Fact] public void SameColorValue_DifferentIDs_StaysTwoColors()
[Fact] public void NotAFile_IsNull()
```

- [ ] **Step 2: Implement.** The legacy reader holds private copies of the old shapes (`LegacyFilter` with inline `GroupList` and `CustomColorCollection`, rules with a `FilterColor` value), read with the existing converters. A rule's color is matched to a library color by ID; if it is not in the file's color lists, the color is added as a library color so nothing is lost. Detection keeps today's rule: the old filter file has `GroupList`, the group file has `Group`, the block file has `Block` (see `HasProperty` in `FilterStore`).
- [ ] **Step 3:** Change `Legacy_Filter_Compiles_AsBefore` (Task 1) to go through the reader, merge the export into an empty library and compile with `Compile(library, filterID)`. Expected text is the same golden file.
- [ ] **Step 4:** Run. `git add`.

---

### Task 5: Library store

**Files:**
- Create: `Application/Interfaces/ILibraryStore.cs`, `Storage/LibraryStore.cs`
- Modify: `Presentation/ServiceCollectionExtensions.cs`, `WindowsApp/MauiProgram.cs` (where `FilterStore` is registered)
- Test: `PoE2ItemFilter/LibraryStoreTest.cs`

**Interfaces:**
- Produces: `ILibraryStore { Task<Library> Read(); Task Write(Library) }`. `library.json` in the app data folder, next to `recovery.json`.

- [ ] **Step 1: Write the tests**

```csharp
[Fact] public async Task Write_Then_Read_ReturnsTheSameLibrary()
[Fact] public async Task Read_NoFile_ReturnsAnEmptyLibrary()
[Fact] public async Task Read_DamagedFile_ReturnsAnEmptyLibrary_AndKeepsTheFile()   // renamed to library.damaged.json, never deleted
[Fact] public async Task Write_IsAtomic()   // written beside and moved over, as `WriteRecovery` does
[Fact] public async Task FirstRun_WithARecoveryCopy_MigratesItIntoTheLibrary()
```

- [ ] **Step 2: Implement** as `FilterStore.WriteRecovery` does (write gate, temp file, `File.Move(..., overwrite: true)`). A first run with no `library.json` but with an old `recovery.json` runs the Task 4 reader on it, writes the library, and leaves `recovery.json` in place until the next successful library write.
- [ ] **Step 3:** The recovery file becomes a copy of the library. Change `RecoveryCopy` (Application/Models) to hold a `Library`; update `FilterRecoveryWatcher`, `RecoveryScheduler`, `FilterRecoveryState` and `RecoveryOffer.razor`. Grep for `RecoveryCopy` and `WriteRecovery`.
- [ ] **Step 4:** Run. `git add`.

---

### Task 6: One Library feature in Fluxor

**Files:**
- Create: `Presentation/Features/Library/{LibraryState,LibraryActions,LibraryReducers,LibraryEffects,LibrarySelectors}.cs`
- Delete (with `git rm`, after Step 4): `Presentation/Features/Editing/FilterState.cs`, `FilterSelectors.cs` and the actions and reducers that Library replaces (`BlockActions`/`BlockReducers`, `GroupActions`/`GroupReducers`, `ColorActions`/`ColorReducers`, `ImportActions`/`ImportReducers`). `RuleActions`/`RuleReducers` stay and change to edit a library block.
- Modify: `Features/Shell/FilterShellState.cs`, `Features/Files/*`

**Interfaces:**
- Produces: `LibraryState { Library Library; Guid? OpenFilterID; bool IsLoading }`. Actions are intent-based and keyed by ID: `AddColor/AddBlock/AddGroup/AddFilter`, `Rename…`, `Delete…` (moves to the trash), `RestoreFromTrash`, `EmptyTrash`, `AddGroupToFilter(filterID, groupID, index)`, `RemoveGroupFromFilter`, `SetGroupEnabled`, `MoveGroupInFilter`, `AddBlockToGroup`, `RemoveBlockFromGroup`, `MoveBlockInGroup`, `Duplicate…` (new IDs for the item only, never for the things it references: that is a copy of the item that points at the same blocks, a deliberate choice, and the spec's "duplicate for this filter" is this action followed by `ReplaceGroupInFilter`).
- Consumes: Tasks 2 to 5.

- [ ] **Step 1: Write the reducer tests** for every action, including: delete a color in use clears the rules; restore from the trash brings the links back; an edit that changes nothing returns the same state instance.
- [ ] **Step 2: Implement** the reducers on `Library.With…`. Effects: load the library on start, write it (debounced, as `RecoveryScheduler` does) after any change, and then drop the recovery copy.
- [ ] **Step 3:** Move the file operations to the new model: export of a filter, group or block writes a `LibraryExport` (the item and its closure, from `Library.ClosureOf`); import merges a `LibraryExport` into the library, skipping IDs that exist, and for a filter file also adds the filter. A file that holds nothing is "the file is not a library file", as today's messages say.
- [ ] **Step 4:** Move every component to the new selectors (Grep `IState<FilterState>` and `FilterSelectors`). Open filter comes from `OpenFilterID`. `BlockPage` and `GroupPage` keep their routes in this plan and read library items by ID (Plan 2 moves them out of the filter).
- [ ] **Step 5:** Run the namespace and the app build. Expected: pass, `0 Error(s)`. `git add`.

---

### Task 7: Dependency closure and usage

**Files:**
- Create: `Domain/Services/LibraryClosure.cs`
- Test: `PoE2ItemFilter/LibraryClosureTest.cs`

The routine the spec says export, publish and subscribe share.

- [ ] **Step 1: Write the tests**

```csharp
[Fact] public void Closure_OfAGroup_IsItsBlocksAndTheirColors_InDependencyOrder()
[Fact] public void Closure_OfAFilter_IsItsGroupsAndEverythingBelow()
[Fact] public void Closure_HasEachItemOnce()
[Fact] public void Closure_OfAMissingItem_ReportsWhatIsMissing_AndStillReturnsTheRest()
[Fact] public void Merge_SkipsItemsThatAreAlreadyThere()
```

- [ ] **Step 2: Implement** `LibraryClosure.Of(library, kind, id)` and `Library.Merge(LibraryExport)`. Use it in Task 6 Step 3 for export and import.
- [ ] **Step 3:** Run. `git add`.

---

### Task 8: Check in the running app

No code. Per `docs/specs/poe2itemfilter/2026-12-10-settings-and-folders-design.md`, the previous pieces were left "not yet checked by hand", so this task makes that explicit.

- [ ] Open an old filter file: it imports, shows its groups, compiles to the same text as before (compare to a compile from the version before this plan).
- [ ] Edit a group used by two filters: both change.
- [ ] Delete a color in use: blocks lose it. Restore: they get it back.
- [ ] Export a group and import it into a new, empty library: the blocks and colors come along.
- [ ] Close the app during a change and start it again: nothing lost; no `library.damaged.json`.

If anything fails, say which step and what the app showed. Do not mark the plan done on a build alone.
