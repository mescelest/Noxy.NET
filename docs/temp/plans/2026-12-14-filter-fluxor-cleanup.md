# Item filter Fluxor cleanup Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Immutable filter models, one organised filter state with intent actions, and file operations in their own feature, without changing how Magpie looks or what it writes.

**Architecture:** The models become immutable behind `IReadOnlyList` / `IReadOnlyDictionary` properties whose `init` copies into immutable collections, so the file format is unchanged. Editing lives in `Features/Editing`, file operations in `Features/Files`; effects end in editing actions. Components select the state's own instances.

**Tech Stack:** .NET 11, Fluxor 6.11.0, System.Text.Json (`ReferenceHandler.Preserve`), MAUI Blazor (Windows), xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-14-fluxor-cleanup-design.md`

## Global Constraints

- A filter or export file that loaded before loads the same and compiles to the same text. Base types and color types keep their order.
- Never declare a serialized property as `ImmutableList<T>` or another immutable collection type: saved files would not load.
- No layout or styling change. Shell, settings and recovery change only where a type or action they use changes.
- Never commit. End each task with `git add` of the files it touched, by name. The working tree holds unrelated uncommitted work: leave it alone.
- Move files with `git mv`. The only files this plan removes are `FilterFeatureReducers.cs`, `FilterFeatureEffects.cs` and `FilterFeatureState.cs` (the last by moving it), with their tests moved to new names.
- Switches list every case. Parameters are `[EditorRequired]`, not `required`. No ternaries or `&&` in Razor markup.
- Unit tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -namespace "Noxy.NET.Test.PoE2ItemFilter"` (`dotnet test` is refused). One class: `-- -class "*FilterStoreTest"`.
- App build (the app may be running): `dotnet build Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp -f net11.0-windows10.0.19041.0 -p:OutDir=<scratchpad>/magpie/`. Expected: `0 Error(s)`.

## Review Focus

- A file with `null` where a list belongs (hand edited): it loads with an empty list, and never throws. (Task 2)
- A filter with cloned groups and blocks, which now share lists and so are written with `$ref`: it loads back the same, also as a recovery copy. (Task 2)
- A block import finishing after its group was deleted: nothing changes, not even the colors. (Task 4)
- Two file operations overlapping (Ctrl+S while an import dialog is open): busy until both are done. (Task 4)
- Dragging a condition past styling rules that sit between conditions: it lands where the target is. (Task 6)

---

### Task 1: Pin what files load and compile to today

**Files:**
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/FilterFileCompatibilityTest.cs`
- Create: `.../PoE2ItemFilter/Resources/{Filter,Group,Block}EveryRule.json`, `.../Golden/{Filter,Group,Block}EveryRule.canonical.json`, `.../Golden/FilterEveryRule.filter`

**Interfaces:**
- Produces: the test class `FilterFileCompatibilityTest`, which no later task changes.

No model or app code changes in this task: these tests describe the code as it is.

- [ ] **Step 1: Write the tests**

```csharp
[Fact] public void Filter_LoadsAndCompilesAsBefore()      // Resources/FilterEveryRule.json -> Golden/FilterEveryRule.filter
[Fact] public void Filter_IsSavedAsBefore()               // Canonical(SerializeFilter(loaded)) == Golden/FilterEveryRule.canonical.json
[Fact] public void GroupExport_IsSavedAsBefore()
[Fact] public void BlockExport_IsSavedAsBefore()
[Fact] public async Task RecoveryCopy_LoadsAsBefore()     // WriteRecovery(loaded), ReadRecovery: same compiled text as the golden
```

`private static string Canonical(string json)` parses with `JsonNode`, collects every `$id`, then rewrites: `{"$ref": x}` becomes a copy of that object, `{"$id", "$values"}` becomes the array, `$id` is dropped; property order and `$type` stay; indented, `\n` line ends. This compares content, not which instances happen to be shared.

Recording, only when `UPDATE_GOLDEN=1` (as `FilterCompilerTest` does): a missing resource is first written from a sample built in the test. The sample: two groups of two blocks; every keyword `FilterRule.FromKeyword` accepts, each with a value other than its default; color lists inserted in the order Border, Text, Background with two colors each, one `Text` color used by two rules; base types including one the game data does not know and one outdated; a `Hide` block; a group with an empty name. No `ClassList` values (today they are not read back).

- [ ] **Step 2: Record and run**

Run once with `UPDATE_GOLDEN=1`, then without: `-- -class "*FilterFileCompatibilityTest"`. Expected: 5 passed both times. Read the recorded files: they hold `$id`, `$ref`, every `$type`, and `### Border` before `### Text`.

- [ ] **Step 3: See that they can fail**

Change one color number in `Golden/FilterEveryRule.filter`, run, expect 2 FAIL (`Filter_LoadsAndCompilesAsBefore`, `RecoveryCopy_LoadsAsBefore`), change it back.

- [ ] **Step 4: Stage** the new test, resource and golden files.

### Task 2: Immutable models

**Files:**
- Modify: `Noxy.NET.PoE2ItemFilter.Domain/Abstractions/FilterEntity.cs`, `Domain/Models/{Filter,FilterGroup,FilterBlock,FilterRule,FilterColor,FilterComparatorInt,FilterComparatorRarity}.cs`
- Modify (only as far as needed to compile): `Presentation/Features/FilterFeature{State,Reducers,Effects}.cs`, `WindowsApp/Components/Inspector/BlockBaseTypes.razor`, `BaseTypePicker.razor`
- Test: create `.../PoE2ItemFilter/FilterImmutabilityTest.cs`; adapt `FilterCompilerTest`, `FilterStoreTest`, `FilterFeatureReducersTest` where they mutate (`.Add`, `[type] =`, `.Value =` become `with`)

**Interfaces:**
- Produces:
  - `FilterEntity.ID { get; init; }`; every `set` in the listed models is `init`.
  - `Filter`: `IReadOnlyList<FilterGroup> GroupList`, `IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> CustomColorCollection`, `IReadOnlyList<FilterColor> GetColorList(FilterColorTypeEnum)` (the stored instance), `Filter WithColorList(FilterColorTypeEnum type, IEnumerable<FilterColor> colorList)`.
  - `FilterGroup.BlockList`: `IReadOnlyList<FilterBlock>`.
  - `FilterBlock`: `IReadOnlyList<string> ClassList`, `IReadOnlyList<BaseType> BaseTypeList`, `IReadOnlyList<FilterRule> RuleList`.

- [ ] **Step 1: Write the failing tests**

```csharp
// With leaves what it does not touch as it is.
Filter renamed = filter with { Name = "x" };
Assert.Same(filter.GroupList, renamed.GroupList);
Assert.Same(filter.CustomColorCollection, renamed.CustomColorCollection);
Assert.Same(block.RuleList, (block with { Name = "x" }).RuleList);
Assert.Same(block.BaseTypeList, (block with { BaseTypeList = block.BaseTypeList }).BaseTypeList);

// What was passed in can change afterwards without the model changing.
List<FilterRule> source = [rule];
FilterBlock made = new() { RuleList = source };
source.Clear();
Assert.Single(made.RuleList);
Assert.Throws<NotSupportedException>(() => ((IList<FilterRule>)made.RuleList).Clear());
Assert.Throws<NotSupportedException>(() => ((IDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>)filter.CustomColorCollection).Clear());

// Base types: in the order given, each once.
Assert.Equal([warden, relic], new FilterBlock { BaseTypeList = [warden, relic, warden] }.BaseTypeList);

// Classes are read back now.
Assert.Equal(["Bows"], store.DeserializeBlock(store.SerializeBlock(new(new() { ClassList = ["Bows"] }, [])))!.Block!.ClassList);

// Review focus: null lists, and shared lists.
Assert.Empty(store.DeserializeFilter("""{"Name":"x","GroupList":null}""")!.GroupList);
Assert.Empty(store.DeserializeFilter("""{"Name":"x","GroupList":[{"Name":"g","BlockList":null}]}""")!.GroupList[0].BlockList);
FilterGroup group = FilterGroup.Default;
Filter twice = new() { Name = "x", GroupList = [group, group with { ID = Guid.NewGuid() }] };
string json = store.SerializeFilter(twice);
Assert.Contains("$ref", json);
Assert.Equal(compiler.Compile(twice).Text, compiler.Compile(store.DeserializeFilter(json)!).Text);
```

- [ ] **Step 2: Run** `-- -class "*FilterImmutabilityTest"`. Expected: FAIL (does not compile: `ClassList` has no `init`, `WithColorList` missing).

- [ ] **Step 3: Implement**

Each collection is a backing field plus `get` / `init`. `init` accepts `null` as empty, keeps a value that is already the immutable type (for base types and classes: and has no duplicates), and otherwise copies. The color dictionary is wrapped in a private nested subclass of `ReadOnlyDictionary<,>` in `Filter`, built from a fresh `Dictionary` in the order of the input, with each list immutable; a value of that subclass is kept. Delete the three `protected` copy constructors.

- [ ] **Step 4: Run** the whole item filter namespace and the app build. Expected: all pass (the Task 1 tests unchanged), `0 Error(s)`.

- [ ] **Step 5: Stage.**

### Task 3: One filter state and selectors that return what is there

**Files:**
- Move: `Presentation/Features/FilterFeatureState.cs` to `Presentation/Features/Editing/FilterState.cs`
- Create: `Presentation/Features/Editing/FilterSelectors.cs`
- Modify: `FilterFeature{Reducers,Effects}.cs`, `FilterRecoveryState.cs`, `Services/FilterRecoveryWatcher.cs`, `ServiceCollectionExtensions.cs` (if it names the type), `WindowsApp/MauiProgram.cs`, `WindowsApp/_Imports.razor`
- Modify components: `Groups/{BlockPage,BlockRow,GroupBlockList,GroupCard,GroupOverview,GroupPage,GroupRow}.razor`, `Inspector/{BaseTypePicker,BlockBaseTypes,BlockInspector,BlockRuleEditor,BlockStylingEditor,ColorTable}.razor`, `Compositions/RuleComponentDispatcher.razor`, `Layouts/FilterSidebar.razor`, `Pages/{Group,Block}.razor`
- Test: rewrite `.../PoE2ItemFilter/FilterSelectorTest.cs`; rename the type in the other tests

**Interfaces:**
- Produces, in namespace `Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing`:
  - `[FeatureState] record FilterState { Filter Filter; bool IsLoading; }` (default filter as today; `IsLoading` goes in Task 4)
  - `static class FilterSelectors`: `Func<FilterState, FilterGroup?> SelectGroup(Guid groupID)`, `Func<FilterState, FilterBlock?> SelectBlock(Guid groupID, Guid blockID)`, `Func<FilterState, IReadOnlyList<Guid>> SelectGroupIDList()`, `bool IsSameList(IReadOnlyList<Guid> a, IReadOnlyList<Guid> b)`, `Func<FilterState, IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>> SelectColorCollection()`, `Func<FilterState, IReadOnlyList<FilterColor>> SelectColorList(FilterColorTypeEnum type)`
  - No other selectors.

- [ ] **Step 1: Write the failing tests**

```csharp
Assert.Null(FilterSelectors.SelectGroup(Guid.NewGuid())(state));
Assert.Null(FilterSelectors.SelectBlock(groupA.ID, Guid.NewGuid())(state));

FilterState other = state with { Filter = state.Filter with { Name = "renamed" } };
Assert.Same(FilterSelectors.SelectGroup(groupA.ID)(state), FilterSelectors.SelectGroup(groupA.ID)(other));
Assert.Same(FilterSelectors.SelectBlock(groupA.ID, blockA.ID)(state), FilterSelectors.SelectBlock(groupA.ID, blockA.ID)(other));
Assert.Same(FilterSelectors.SelectColorCollection()(state), FilterSelectors.SelectColorCollection()(other));
Assert.Same(FilterSelectors.SelectColorList(FilterColorTypeEnum.Text)(state), FilterSelectors.SelectColorList(FilterColorTypeEnum.Text)(other));
Assert.True(FilterSelectors.IsSameList(FilterSelectors.SelectGroupIDList()(state), FilterSelectors.SelectGroupIDList()(other)));
```

- [ ] **Step 2: Run** `-- -class "*FilterSelectorTest"`. Expected: FAIL (does not compile: `FilterSelectors` missing).

- [ ] **Step 3: Implement** the state and selectors, and follow the rename.

- [ ] **Step 4: Change the components**

- Every component that reads the filter injects `IStateSelection<FilterState, T>`, not `IState<FilterState>`. `BlockPage` selects `bool` (the block exists), `GroupPage` and `GroupBlockList` the group, `ColorTable` its color list, `FilterSidebar` the `Filter` (it keeps reading `IsLoading` from an `IState` until Task 4). `GroupOverview` passes `FilterSelectors.IsSameList` as `valueEquals` to `Select`.
- A selection is set once, so `Pages/Group.razor` renders `<GroupPage @key="ID" .../>` and `Pages/Block.razor` renders `<BlockPage @key="BlockID" .../>`.
- Where the selected group or block is `null`, a component renders nothing; `GroupPage` and `BlockPage` keep their "not in the filter" states. Use an `Exists` property and `@if (Exists)` around the markup, also guarding `BaseTypePicker.OnParametersSet`.
- `GroupPage.ChangeNameHandler` uses the selected group instead of searching the state.

- [ ] **Step 5: Run** the namespace and the app build. Expected: all pass, `0 Error(s)`.

- [ ] **Step 6: Stage** (the move with `git mv`).

### Task 4: File operations in their own feature

**Files:**
- Create: `Presentation/Features/Files/{FilterFileState,FilterFileActions,FilterFileReducers}.cs`
- Move: `Features/FilterFeatureEffects.cs` to `Features/Files/FilterFileEffects.cs`
- Create: `Features/Editing/{ImportActions,ImportReducers}.cs` (the two merge reducers and their helpers move here from `FilterFeatureReducers.cs`)
- Modify: `FilterFeatureReducers.cs` (file and merge actions leave), `Editing/FilterState.cs` (drop `IsLoading`), `FilterRecoveryState.cs`, `_Imports.razor`, `BlockContextMenu`, `GroupContextMenu`, `GroupListHeader`, `GroupSelectionMenu`, `FilterSidebar`, `HotkeyWatcher`
- Test: move `FilterFeatureEffectsTest.cs` to `FilterFileEffectsTest.cs`; create `FilterFileStateTest.cs`; adapt `FilterRecoveryTest`, `FilterFeatureReducersTest`; add `ThrowOnOpen` to `Fakes/FakeFileDialogs.cs`

**Interfaces:**
- Produces, in `Features.Files`:
  - `[FeatureState] record FilterFileState { int RunningCount; bool IsBusy => RunningCount > 0; }`
  - `ExportFilterAction`, `ImportFilterAction`, `ExportGroupAction(Guid GroupID)`, `ExportGroupsAction(IReadOnlyList<Guid> GroupIDList)`, `ImportGroupsAction`, `ExportBlockAction(Guid GroupID, Guid BlockID)`, `ImportBlockAction(Guid GroupID)`, `SaveFilterAction`, `FilterFileFinishedAction`
- Produces, in `Features.Editing`:
  - `ReplaceFilterAction(Filter Filter)`, `MergeGroupAction(FilterGroup Group, IReadOnlyList<FilterColorExport> ColorList)`, `MergeBlockAction(Guid GroupID, FilterBlock Block, IReadOnlyList<FilterColorExport> ColorList)`

- [ ] **Step 1: Write the failing tests**

State: each of the eight start actions raises `RunningCount` by one; `FilterFileFinishedAction` lowers it, never below 0; two starts and one finish is still `IsBusy`.

Effects (update the existing ones to the new actions, then add):

```csharp
// Every operation, success, cancel or failure, ends with exactly one FilterFileFinishedAction, last.
// Failures: one error toast with this message.
"The filter could not be saved: file is locked"
"The filter could not be exported: file is locked"        // ThrowOnSave
"The filter could not be imported: file is locked"        // ThrowOnOpen
"The filter could not be imported: the file is not a filter."   // "not json", "", "   "
"The group could not be exported: file is locked"
"The block could not be exported: file is locked"
"The block could not be imported: the file is not a block."     // "not json", "{ \"Group\": {} }"
"The block could not be imported: file is locked"
"The groups could not be imported: file is locked"
// "The groups could not be exported: ..." and the skipped-files warning stay as they are.
```

Cancel (`TextToOpen = null`, `SaveResult = false`): no toast, and for imports nothing dispatched but the finish. `ExportGroupAction` for an unknown ID writes nothing (replaces `ExportGroup_UnknownGroup_ExportsTheDefaultGroup_...`).

Merge (review focus):

```csharp
Assert.Same(state, ImportReducers.ReduceMergeBlock(state, new(Guid.NewGuid(), block, [new(FilterColorTypeEnum.Text, newColor)])));
```

- [ ] **Step 2: Run** `-- -class "*FilterFile*"`. Expected: FAIL (does not compile).

- [ ] **Step 3: Implement.** In `FilterFileEffects`, one helper carries every effect: `private Task Run(string failureText, Func<Task> process)` shows `$"{failureText}: {e.Message}"` on an exception and dispatches `FilterFileFinishedAction` in `finally`. Imports dispatch their editing action only for a file that could be read.

- [ ] **Step 4: Update the components** to the new actions. `FilterSidebar` injects `IState<FilterFileState>` and disables "Compile and save" while `IsBusy`.

- [ ] **Step 5: Run** the namespace and the app build. Expected: all pass, `0 Error(s)`.

- [ ] **Step 6: Stage.**

### Task 5: Intent actions for groups and blocks

**Files:**
- Create: `Features/Editing/{GroupActions,GroupReducers,BlockActions,BlockReducers}.cs`
- Modify: `Domain/Models/{Filter,FilterGroup,FilterBlock}.cs`, `FilterFeatureReducers.cs` (group and block parts leave)
- Modify: `GroupListHeader`, `GroupOverview`, `GroupPage`, `GroupContextMenu`, `GroupSelectionMenu`, `GroupBlockList`, `BlockContextMenu`, `BlockInspector`, `BlockRuleEditor` (visibility), `BlockStylingEditor` (color, alert and drop sound), `BlockBaseTypes`, `BaseTypePicker`, `FilterSidebar`
- Test: create `GroupReducersTest.cs`, `BlockReducersTest.cs` (move the group and block tests out of `FilterFeatureReducersTest.cs`)

**Interfaces:**
- Produces, domain: `Filter Filter.WithGroup(Guid groupID, Func<FilterGroup, FilterGroup> change)`, `FilterGroup FilterGroup.WithBlock(Guid blockID, Func<FilterBlock, FilterBlock> change)`. Both return `this` when the item is missing or `change` returns it unchanged. `FilterBlock.WithColor` returns `this` when the color is the one it has. `FilterGroup.AddBlock`, `RemoveBlock`, `TryReplaceBlock` are removed.
- Produces, actions:
  - `AddGroupAction`, `RenameGroupAction(Guid GroupID, string Name)`, `MoveGroupAction(Guid GroupID, int Index)`, `RemoveGroupAction(Guid GroupID)`, `RemoveGroupsAction(IReadOnlyList<Guid> GroupIDList)`, `CloneGroupAction(Guid GroupID)`
  - `AddBlockAction(Guid GroupID)` and, each starting `(Guid GroupID, Guid BlockID`: `RenameBlockAction(.., string Name)`, `SetBlockVisibilityAction(.., bool IsShow)`, `SetBlockColorAction(.., FilterKeywordEnum Keyword, FilterColor? Color)`, `SetBlockAlertSoundAction(.., FilterKeywordEnum? Keyword)`, `SetBlockDropSoundAction(.., FilterDropSoundEnum Mode)`, `SetBlockBaseTypesAction(.., IReadOnlyList<BaseType> BaseTypeList)`, `MoveBlockAction(.., int Index)`, `RemoveBlockAction(..)`, `CloneBlockAction(..)`

- [ ] **Step 1: Write the failing tests**

For every action above, one test for what it changes and:

```csharp
// Untouched parts are the same instance (two groups, two blocks; the action edits the first).
Assert.Same(state.Filter.GroupList[1], result.Filter.GroupList[1]);
Assert.Same(state.Filter.GroupList[0].BlockList[1], result.Filter.GroupList[0].BlockList[1]);
Assert.Same(state.Filter.CustomColorCollection, result.Filter.CustomColorCollection);

// Nothing to change gives the same state: unknown group or block, same name, same visibility,
// same color, same sound, same base types in the same order, move to the same or an impossible
// index, remove of an unknown id or an empty list.
Assert.Same(state, result);
```

The expectations of the existing group and block tests (order after move, new IDs on clone) carry over unchanged.

- [ ] **Step 2: Run** `-- -class "*GroupReducersTest" -class "*BlockReducersTest"`. Expected: FAIL (does not compile).

- [ ] **Step 3: Implement.** Reducers are one call to `WithGroup` / `WithBlock` and return `state` when the `Filter` instance is the same. Equal values are checked before `with`, which would make a new instance.

- [ ] **Step 4: Update the components** to dispatch these actions. None of them builds a model any more; `BlockBaseTypes` passes the list without the removed item, `BaseTypePicker` passes `[.. _draft.Selected]`.

- [ ] **Step 5: Run** the namespace and the app build. Expected: all pass, `0 Error(s)`.

- [ ] **Step 6: Stage.**

### Task 6: Intent actions for rules and colors

**Files:**
- Create: `Features/Editing/{RuleActions,RuleReducers,ColorActions,ColorReducers}.cs`
- Modify: `Domain/Models/{FilterBlock,Filter}.cs`
- Remove: `Features/FilterFeatureReducers.cs` (empty by now)
- Modify: `BlockRuleEditor`, `BlockStylingEditor`, `RuleComponentDispatcher`, `ColorEditor`, `ColorTable`
- Test: create `RuleReducersTest.cs`, `ColorReducersTest.cs`; remove `FilterFeatureReducersTest.cs` once its remaining tests have moved (merge tests to `ImportReducersTest.cs`)

**Interfaces:**
- Consumes: `Filter.WithGroup`, `FilterGroup.WithBlock`, `Filter.WithColorList`.
- Produces, domain: `FilterBlock FilterBlock.WithRuleMovedTo(Guid ruleID, Guid targetRuleID)` (replaces `MoveRule`; `RemoveRule` returns `FilterBlock`); both return `this` when there is nothing to do.
- Produces, rule actions, each starting `(Guid GroupID, Guid BlockID`: `AddConditionAction(..)`, `EnableRuleAction(.., FilterKeywordEnum Keyword)`, `ChangeRuleKeywordAction(.., Guid RuleID, FilterKeywordEnum Keyword)`, `ChangeRuleValueAction(.., FilterRule Rule)` (the rule with its new value), `MoveRuleAction(.., Guid RuleID, Guid TargetRuleID)`, `RemoveRuleAction(.., Guid RuleID)`, `CloneRuleAction(.., Guid RuleID)`
- Produces, color actions, each starting `(FilterColorTypeEnum Type`: `AddColorAction(..)` (white, unnamed), `RenameColorAction(.., Guid ColorID, string Name)`, `SetColorValueAction(.., Guid ColorID, int Red, int Green, int Blue, int Alpha)`, `CloneColorAction(.., Guid ColorID)`, `RemoveColorAction(.., Guid ColorID)`

A color edit changes the color list only, as today: rules keep the color they hold.

- [ ] **Step 1: Write the failing tests**

The same two shapes as Task 5 for every action (untouched rules, blocks and color lists are the same instance; no-op gives the same state: same keyword, equal value, enable of a rule that is there, move onto itself, unknown ids). Plus:

```csharp
// Review focus: conditions a, c with styling s between them: [a, s, c].
Assert.Equal([s.ID, c.ID, a.ID], Ids(Reduce(new MoveRuleAction(g, b, a.ID, c.ID))));
Assert.Equal([c.ID, a.ID, s.ID], Ids(Reduce(new MoveRuleAction(g, b, c.ID, a.ID))));
```

- [ ] **Step 2: Run** `-- -class "*RuleReducersTest" -class "*ColorReducersTest"`. Expected: FAIL (does not compile).

- [ ] **Step 3: Implement**, then **Step 4: update the components.** `BlockRuleEditor.OnSortableListUpdate` passes the two shown rules' IDs and no longer computes an index. `ColorEditor` and `ColorTable` no longer build colors.

- [ ] **Step 5: Run** the namespace and the app build. Expected: all pass, `0 Error(s)`.

- [ ] **Step 6: Stage.**

### Task 7: Check the whole thing and write it down

**Files:**
- Modify: `docs/specs/poe2itemfilter/2026-12-14-fluxor-cleanup-design.md` (add "Built"), `Noxy.NET.PoE2ItemFilter/README.md` if its project table no longer fits

- [ ] **Step 1: Look for leftovers.** Search `Noxy.NET.PoE2ItemFilter` for `FilterFeature`, `IsLoading`, `IState<FilterState>` in components, and `{ get; set; }` in `Domain/Models`. Expected: nothing (components' own parameters aside).

- [ ] **Step 2: Run** the whole unit test project and the app build. Expected: all pass, `0 Error(s)`.

- [ ] **Step 3: Hand the manual check to the user** (there are no component tests):
  - Open a filter saved before the change; it looks and compiles the same.
  - Go from one group to another through the sidebar: the page shows the group chosen.
  - Rename group, block and color; change rules, styling and base types; the list and preview follow.
  - Drag groups, blocks and rules.
  - Clone, delete (also the group or block on screen), multi-select.
  - Import and export a filter, groups and a block; cancel each once.
  - Quit with unsaved changes, restart, restore.

- [ ] **Step 4: Add "Built"** to the spec (date, what differs from the design, what was not checked by hand), and stage. The plan and its ledgers are deleted once the user is satisfied.
