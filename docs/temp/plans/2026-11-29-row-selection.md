# Row Selection Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One immutable `RowSelection` class holds the rules of ticking rows, and Library, Organise, Playlist and Queue all use it instead of four copies.

**Architecture:** `RowSelection` lives in `Noxy.NET.MediaPlayer.Presentation/Models/` and is unit tested there. Library and Organise keep it in their Fluxor state (reducers call it); Playlist and Queue hold one in a page field. Components keep their `SelectedSet` and `SelectedKeyList` parameters.

**Tech Stack:** C# 14, Fluxor, xUnit v3, Blazor (MAUI).

**Spec:** `docs/specs/mediaplayer/2026-11-29-row-selection-design.md`

## Global Constraints

- No commits (project rule): `git add` new files, never `git commit`.
- The behaviour the user sees does not change. Pre-production: no compatibility with the old state shape.
- A hidden ticked row is lost only by `Keep` and `Clear`, never by ticking all.
- One class per file; `RowSelection` carries the behaviour, not a static helper class.
- Test command: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*<Name>"` (xunit v3; `dotnet test` is refused on .NET 10). App compile check: `dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.App/Noxy.NET.MediaPlayer.App.csproj -f net10.0-windows10.0.19041.0 -p:OutDir=<scratchpad>/appout/` (the user's running app locks `bin/`).
- Mediaplayer UI text says "song"; no text changes are expected.

## Review Focus

- Select all with a search active ticks only the shown rows and keeps ticks the search hides; a second press unticks only the shown ones.
- Select all with no shown rows does nothing and is never "all selected".
- Organise at the limit: ticking a row is ignored, unticking works, select all ticks in order up to the limit, a selection already over the limit has `Room` 0 (never negative).
- A library reload, a playlist refresh and a queue change drop the ticks of rows that are gone and keep the rest (and the limit).
- The same key can appear once only: toggling an already-ticked key unticks it, and `ToggleAll` with duplicate shown keys does not count a key twice.
- Playlist: the same media file can be two entries, so a key is the entry ID, not the media file ID.

---

### Task 1: `RowSelection`

**Files:**
- Create: `Noxy.NET.MediaPlayer.Presentation/Models/RowSelection.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/RowSelectionTest.cs`

**Interfaces:**
- Produces, on `public sealed class RowSelection` (immutable; every change returns a new instance, or `this` when nothing changed):
  - `static RowSelection Empty { get; }`, `static RowSelection WithLimit(int limit)`, `static RowSelection Of(IEnumerable<Guid> keys, int? limit = null)`
  - `IReadOnlySet<Guid> KeySet { get; }`, `int Count { get; }`, `int? Limit { get; }`, `int? Room { get; }` (null without a limit, never below 0 with one), `bool Contains(Guid key)`
  - `RowSelection Toggle(Guid key)`: unticks a ticked key; ticks an unticked key only when there is room.
  - `RowSelection ToggleAll(IReadOnlyList<Guid> shownKeyList)`: when `IsAllSelected(shownKeyList)` it unticks the shown keys; otherwise it ticks the shown keys that are not ticked, in order, until the limit. Keys not shown are untouched.
  - `bool IsAllSelected(IReadOnlyList<Guid> shownKeyList)`: the list is not empty and every key in it is ticked.
  - `int HiddenCount(IReadOnlyList<Guid> shownKeyList)`: ticked keys not in the list.
  - `List<Guid> OrderedKeyList(IReadOnlyList<Guid> shownKeyList)`: ticked shown keys in the order shown, then ticked hidden keys.
  - `RowSelection Keep(IEnumerable<Guid> keys)`, `RowSelection Clear()` (keeps the limit)
  - `int NewKeyCount(IEnumerable<Guid> keys)` (distinct keys not ticked), `bool CanAdd(IEnumerable<Guid> keys)` (`Room is null || NewKeyCount(keys) <= Room`)

- [ ] **Step 1: Write the failing tests** in `RowSelectionTest.cs` (name → assertion):
  - `Toggle_TicksAnUntickedKey_AndUnticksATickedOne`; `Toggle_ReturnsTheSameInstance_WhenTheLimitIsFull` (`ReferenceEquals`).
  - `Toggle_AtTheLimit_IgnoresATick_ButAllowsAnUntick` (limit 2, two keys ticked: a third is not added; untick works).
  - `ToggleAll_WithNoneTicked_TicksEveryShownKey`; `..._WithSomeTicked_TicksTheRest`; `..._WithAllShownTicked_UntickstheShownOnes`.
  - `ToggleAll_KeepsHiddenTicks_BothWays` (a ticked key not in the shown list survives ticking and unticking all).
  - `ToggleAll_AtTheLimit_TicksInOrderUntilFull` (limit 3, five shown, one already ticked elsewhere: the first two shown are added, the third is not).
  - `ToggleAll_WithNoShownKeys_ChangesNothing`; `ToggleAll_WithDuplicateShownKeys_CountsAKeyOnce`.
  - `IsAllSelected_IsFalseForAnEmptyList`; `IsAllSelected_IsTrueOnlyWhenEveryShownKeyIsTicked`.
  - `HiddenCount_CountsTickedKeysThatAreNotShown`.
  - `OrderedKeyList_FollowsTheOrderShown_NotTheOrderOfTheTicks_AndPutsHiddenKeysLast`.
  - `Keep_DropsKeysThatAreGone_AndKeepsTheLimit`; `Clear_EmptiesTheSelection_AndKeepsTheLimit`.
  - `Room_CountsDown_NeverBelowZero_AndIsNullWithoutALimit` (limit 1000 with 1200 keys via `Of` → `Room == 0`).
  - `NewKeyCount_CountsDistinctUntickedKeys`; `CanAdd_IsFalseOnlyWhenTheNewKeysPassTheRoom` (limit 10, 10 free: 10 new fit, 11 do not; already-ticked keys do not count).
- [ ] **Step 2: Run** `-class "*RowSelectionTest"`. Expected: compile failure (type missing).
- [ ] **Step 3: Implement `RowSelection`** with the signatures above in `Models/RowSelection.cs`. Keep the key set private and expose it as `IReadOnlySet<Guid>`; build a new `HashSet<Guid>` on each change.
- [ ] **Step 4: Run** the same filter. Expected: all PASS.
- [ ] **Step 5: Stage** the two new files.

---

### Task 2: Library feature uses `RowSelection`

**Files:**
- Modify: `Noxy.NET.MediaPlayer.Presentation/Features/Library/FeatureLibraryState.cs`, `FeatureLibraryReducers.cs`
- Modify (only if the compiler asks): `Noxy.NET.MediaPlayer.App/Pages/Library.razor` (it reads `Current.SelectedSet`, `Current.SelectedIDList`, `Current.AllVisibleSelected`, which keep working)
- Test: `.../MediaPlayer/Presentation/FeatureLibraryReducersTest.cs` (existing; it must keep passing)

**Interfaces:**
- Consumes: Task 1's `RowSelection`.
- Produces: `FeatureLibraryState.Selection` (`RowSelection`, default `RowSelection.Empty`) replaces the `HashSet<Guid> SelectedSet` property. These stay as read-only members with unchanged meaning: `SelectedSet` (`IReadOnlySet<Guid>`, = `Selection.KeySet`), `SelectedCount`, `SelectedIDList` (= `Selection.OrderedKeyList(visible IDs)`), `HiddenSelectedCount`, `AllVisibleSelected`.

- [ ] **Step 1: Run the existing tests first.** `-class "*FeatureLibraryReducersTest"`. Expected: PASS (the baseline).
- [ ] **Step 2: Add one failing test** to `FeatureLibraryReducersTest`: `Selection_KeepsTheTicksOfAHiddenRow_WhenAllShownAreToggled` (search hides one ticked row, `ReduceVisibleSelected` twice: the hidden id is in `state.Selection` both times). Run: expected FAIL to compile (`Selection` missing).
- [ ] **Step 3: Change the state and the reducers.** The state's selection members delegate to `Selection`, using `VisibleList.Select(x => x.ID)` as the shown list. `ReduceMediaLoaded` uses `Selection.Keep(media IDs)`; `ReduceSelectionToggled` uses `Toggle`; `ReduceVisibleSelected` uses `ToggleAll(visible IDs)`; `ReduceSelectionCleared` uses `Clear()`.
- [ ] **Step 4: Run** `-class "*FeatureLibraryReducersTest"` and compile the App. Expected: all PASS, App 0 errors.
- [ ] **Step 5: Stage** the changed files.

---

### Task 3: Organise feature uses `RowSelection`

**Files:**
- Modify: `Features/Organise/FeatureOrganiseState.cs`, `FeatureOrganiseReducers.cs`, `ActionOrganiseVisibleSelected.cs`
- Modify: `Noxy.NET.MediaPlayer.App/Pages/Organise.razor` (lines 94-99 and 117-130)
- Test: `.../MediaPlayer/Presentation/FeatureOrganiseReducersTest.cs` (existing; update construction)

**Interfaces:**
- Consumes: Task 1.
- Produces: `FeatureOrganiseState.Selection` (`RowSelection`, default `RowSelection.WithLimit(PresentationConstants.OrganiseSelectionLimit)`) replaces `HashSet<Guid> SelectedSet`. Read-only members kept: `SelectedSet` (`IReadOnlySet<Guid>`), `SelectionRoom` (`int`, = `Selection.Room ?? int.MaxValue`), `NewTickCount(IEnumerable<Guid>)`, `AllFit(IEnumerable<Guid>)` (delegate to `NewKeyCount` and `CanAdd`). `ActionOrganiseVisibleSelected` becomes `record ActionOrganiseVisibleSelected(List<Guid> VisibleIDList)`.

- [ ] **Step 1: Update the existing tests first** so they use the new shape: every `new() { SelectedSet = [...] }` becomes `new() { Selection = RowSelection.Of([...], PresentationConstants.OrganiseSelectionLimit) }`; calls to `ReduceVisibleSelected` drop the `IsAllSelected` argument. Run `-class "*FeatureOrganiseReducersTest"`. Expected: compile failure.
- [ ] **Step 2: Change the state, the action and the reducers.** `ReduceFilterToggled`, `ReduceFilterCleared`, `ReduceSelectionCleared` use `Selection.Clear()`; `ReduceSelectionToggled` uses `Toggle`; `ReduceVisibleSelected` uses `ToggleAll(action.VisibleIDList)`; `ReduceLibraryMediaLoaded` uses `Keep`. `ReduceReset` stays `new()`.
- [ ] **Step 3: Update `Organise.razor`.** `IsAllVisibleSelected`, `HiddenSelectedCount` and `SelectedKeyList` come from `Current.Selection` and the visible IDs; `ToggleAllVisibleSelected` warns when `!Current.Selection.IsAllSelected(ids) && !Current.AllFit(ids)` and dispatches `new ActionOrganiseVisibleSelected(ids)`.
- [ ] **Step 4: Run** `-class "*FeatureOrganiseReducersTest"` and compile the App. Expected: all PASS, App 0 errors.
- [ ] **Step 5: Stage** the changed files.

---

### Task 4: Playlist page uses `RowSelection`

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Pages/Playlist.razor` (`_selectedSet` at line 67 and its uses at lines 23-31, 80-99, 149, 193-218)

**Interfaces:**
- Consumes: Task 1. Keys are playlist entry IDs (`MediaFileTableRow.Key`).
- Produces: a `RowSelection _selection` field replaces `HashSet<Guid> _selectedSet`; `ClearSelection`, `ToggleRow`, `ToggleAllShown`, `IsAllSelected`, `SelectedKeyList` and the refresh that did `IntersectWith(_mediaFileIDMap.Keys)` call `Clear`, `Toggle`, `ToggleAll`, `IsAllSelected`, `OrderedKeyList` and `Keep` on it, with the shown list being `_rowList.Select(x => x.Key)`. The components get `_selection.KeySet` and `_selection.Count`.

- [ ] **Step 1: Replace the field and the handlers** as above; there is no test for a page.
- [ ] **Step 2: Compile the App.** Expected: 0 errors.
- [ ] **Step 3: Stage** the file.

---

### Task 5: Queue page uses `RowSelection`

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Pages/Queue.razor` (`_selectedSet` at line 44 and its uses at lines 12-35, 53-64, 94, 126-142)

**Interfaces:**
- Consumes: Task 1. Keys are queue item IDs (`QueueItem.ItemID`); the shown list is the selectable items in the order of `_model.RowList` (headings are not selectable).
- Produces: a `RowSelection _selection` field; `IsAllSelected` becomes `_selection.IsAllSelected(shown keys)`, `ToggleAll` becomes `_selection = _selection.ToggleAll(shown keys)` (all ticked → unticks them, else ticks them all, which is what the page did), `SelectedKeyList` becomes `_selection.OrderedKeyList(shown keys)`, and the refresh uses `Keep(_rowMap.Keys)`.

- [ ] **Step 1: Replace the field and the handlers** as above.
- [ ] **Step 2: Compile the App.** Expected: 0 errors.
- [ ] **Step 3: Stage** the file.

---

### Task 6: Verification

- [ ] **Step 1: Run the whole unit suite**: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`. Expected: 0 failed.
- [ ] **Step 2: Compile the App.** Expected: 0 errors.
- [ ] **Step 3: Search for leftovers**: `Grep` for `_selectedSet` in `Pages/` and `HashSet<Guid> SelectedSet` in `Features/`. Expected: no matches.
- [ ] **Step 4: Manual check in the running app**, on all four pages: tick a row, tick all (with and without a search), clear, and on Organise the limit warning. Report what was and was not checked.
