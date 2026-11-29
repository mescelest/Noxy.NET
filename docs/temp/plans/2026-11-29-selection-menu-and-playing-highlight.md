# Selection menu, update button and playing highlight Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The right-click menu follows the ticked rows, an X clears the selection, "Update all" becomes a Library button beside Upload, and the playing song is highlighted Spotify-style in the Library, a playlist and Organise.

**Architecture:** Two small pure helpers in `Noxy.NET.MediaPlayer.Presentation` (unit-tested) decide what a right-click acts on and which rows are playing. The Blazor components (App project, no component test harness) call them. The pages get the playing song through a narrow Fluxor `IStateSelection`, so a position tick does not re-render a 5,000-row table.

**Tech Stack:** C# / .NET 10, MAUI Blazor Hybrid, Fluxor 6.11 (`IStateSelection`), xUnit v3.

**Spec:** `docs/specs/mediaplayer/2026-11-29-selection-menu-and-playing-highlight-design.md`

## Global Constraints

- Never commit. `git add` new files only (project rule). No commit steps below.
- One class per file; the new helper types each get their own file in `Presentation/Models/`.
- Mediaplayer UI text says "song" where it names a song; all user-visible text goes through `AppTexts` (`HardCodedTextRuleTest` enforces it). `AppTexts.Designer.cs` is edited by hand next to `AppTexts.resx`.
- Tests: `dotnet build` in the test project, then run `bin/Debug/net10.0/Noxy.NET.Test.UnitTest.exe -noColor` (the project uses the xUnit v3 runner; `dotnet test` does not work on .NET 10 here).
- Building the Windows app: `dotnet build -f net10.0-windows10.0.19041.0` in `Noxy.NET.MediaPlayer.App`; the running app locks the exe, so close it first.
- Do not touch the Queue's own highlight or scrolling (`QueueList`), the checkbox selection modes, or the per-song "Update file metadata" action, the outdated icon and the startup auto-update setting.

## Review Focus

- A right-click on an **unticked** row while others are ticked acts on that row only and leaves the ticks alone (Task 1 test).
- The playing song is **not in the list** (deleted, filtered out by a search, or nothing playing): no row is highlighted and nothing throws (Task 1 test).
- A **playlist with the same song twice**: the exact entry is highlighted when the queue came from this playlist; every copy is highlighted when the queue came from elsewhere (Task 1 tests).
- **Hidden ticked rows** (Organise search hides some): the menu still acts on the whole ticked set, as the old button did; the header's "N hidden" text already says so. No change; do not "fix" it.
- A **large library** must not re-render on every position tick: the pages subscribe through `IStateSelection<FeaturePlayerState, PlayingKey>`, never `IState<FeaturePlayerState>` (Task 5, manual check).

---

### Task 1: The two pure helpers

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Models/SelectionTarget.cs`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Models/PlayingKey.cs`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Models/PlayingRows.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/SelectionTargetTest.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/PlayingRowsTest.cs`

**Interfaces:**
- Produces:
  - `public readonly record struct SelectionTarget(List<Guid> KeyList, bool IsTicked)` with `public static SelectionTarget Resolve(Guid clickedKey, IReadOnlySet<Guid> selectedSet, List<Guid> selectedKeyList)`: the ticked list (`IsTicked` true) when `clickedKey` is in `selectedSet`, otherwise `[clickedKey]` (`IsTicked` false).
  - `public record PlayingKey(Guid? ItemID, Guid? MediaFileID, bool IsPlaying)` with `public static PlayingKey From(PlayerSnapshot snapshot)` (taken from `snapshot.Current` and `snapshot.IsPlaying`; `None` when `Current` is null: `public static PlayingKey None { get; }`).
  - `public static class PlayingRows` with `public static HashSet<Guid> KeysOf(PlayingKey playing, IEnumerable<(Guid Key, Guid MediaFileID)> rowList)`: if any row's `Key` equals `playing.ItemID`, only that key; otherwise every row whose `MediaFileID` equals `playing.MediaFileID`; empty when nothing plays.

- [ ] **Step 1: Write the failing tests.** `SelectionTargetTest`: `Resolve_ATickedRow_ActsOnAllTickedRows` (set {a,b,c}, list [a,b,c], clicked b → KeyList [a,b,c], IsTicked true); `Resolve_AnUntickedRow_ActsOnThatRowOnly` (clicked d → [d], IsTicked false); `Resolve_WithNothingTicked_ActsOnTheClickedRow`; `Resolve_ReturnsTheListInPageOrder` (the returned list equals `selectedKeyList`, not set order). `PlayingRowsTest`: `Library_MatchesTheRowOfThePlayingMediaFile` (rows keyed by media file ID, `ItemID` random → exactly that row); `Playlist_FromThisPlaylist_HighlightsOnlyTheExactEntry` (two rows with the same media file, `ItemID` equals the second row's key → only the second); `Playlist_FromElsewhere_HighlightsEveryCopyOfTheSong` (`ItemID` equals no key → both rows); `NothingPlaying_HighlightsNothing` (`PlayingKey.None`); `ThePlayingSongNotInTheList_HighlightsNothing`; `From_ASnapshotWithNoCurrentItem_IsNone` and `From_CopiesTheItemTheMediaFileAndTheState`.
- [ ] **Step 2: Run them to see them fail** (the types do not exist): build error naming `SelectionTarget` / `PlayingRows`.
- [ ] **Step 3: Implement the three types** as specified above, namespace `Noxy.NET.MediaPlayer.Presentation.Models`.
- [ ] **Step 4: Run the new tests, then the whole unit suite**; all pass.
- [ ] **Step 5: `git add` the five new files** (no commit).

---

### Task 2: The menus follow the selection and lose the three-dots button

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Components/ContextMenus/LibraryContextMenu.razor`
- Modify: `Noxy.NET.MediaPlayer.App/Components/ContextMenus/QueueContextMenu.razor`
- Modify: `Noxy.NET.MediaPlayer.App/Components/ContextMenus/OrganiseContextMenu.razor`
- Modify: `Noxy.NET.MediaPlayer.App/Pages/Library.razor`, `Pages/Playlist.razor`, `Pages/Organise.razor`, `Pages/Queue.razor`

**Interfaces:**
- Consumes: `SelectionTarget.Resolve(...)` from Task 1.
- Produces: the three menu components no longer have a `ShowTrigger` parameter; `OpenAtAsync(MouseEventArgs, Guid)` is unchanged.

- [ ] **Step 1: `LibraryContextMenu`.** Remove the `ShowTrigger` parameter and the trigger `Button`, `IsNothingTicked`, `IsTriggerDisabled`, `HasUpdateAll`, `UpdateAllItem`, `ButtonItemList`, and the `if (!isRow && HasUpdateAll)` branch. `ItemList` becomes: when `_clickedKey` is set, `BuildItemList(SelectionTarget.Resolve(key, SelectedSet, SelectedKeyList))`, otherwise an empty list. `BuildItemList` takes the `SelectionTarget` (replacing its `keyList`/`isTicked`/`isRow` parameters); the "Edit" item shows when the resolved media file list has exactly one entry; `DeleteFromLibrary` clears the selection only when `target.IsTicked`.
- [ ] **Step 2: `QueueContextMenu`.** Same: remove `ShowTrigger`, the trigger button and `IsNothingTicked`; `ItemList` uses `SelectionTarget.Resolve(key, SelectedSet, SelectedKeyList).KeyList` for `BuildItemList`. Its single-row "Play now" rule (`rowList.Count == 1`) stays.
- [ ] **Step 3: `OrganiseContextMenu`.** Remove the `ShowTrigger` parameter and stop passing it to `LibraryContextMenu`.
- [ ] **Step 4: The four pages.** Remove every `ShowTrigger="@HasSelection"` argument; delete `HasSelection` where nothing else uses it.
- [ ] **Step 5: Build the Windows app and run the unit suite**; both pass. Check by hand: right-click a ticked row (menu counts all ticked songs), right-click an unticked row (that row only, ticks unchanged), Edit shows only for one song.
- [ ] **Step 6: Leave `AppTexts.LibraryActions` in the resources** (its only user, the trigger's aria-label, is gone; removing text is a separate cleanup).

---

### Task 3: The X that clears the selection

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/MediaFileHeader.razor` (+ `.razor.css` if the button needs spacing)
- Modify: `Noxy.NET.MediaPlayer.App/Resources/AppTexts.resx` and `AppTexts.Designer.cs`
- Modify: `Pages/Library.razor`, `Pages/Organise.razor`, `Pages/Playlist.razor`, `Pages/Queue.razor`

**Interfaces:**
- Produces: `MediaFileHeader` parameter `[Parameter] public EventCallback OnClearSelection { get; set; }`; `AppTexts.CommonClearSelection` = "Clear selection".

- [ ] **Step 1: Add `CommonClearSelection`** to `AppTexts.resx` (with a comment) and a matching property in `AppTexts.Designer.cs`, following the pattern of `CommonCancel`.
- [ ] **Step 2: In `MediaFileHeader`**, after the counts `span` and before `@ChildContent`, render a ghost icon `Button` (`close` icon, `aria-label`/`title` = `AppTexts.CommonClearSelection`) when `SelectedCount > 0 && OnClearSelection.HasDelegate`; its click invokes `OnClearSelection`.
- [ ] **Step 3: Pass the handler.** Library: dispatch `ActionLibrarySelectionCleared`. Organise: dispatch `ActionOrganiseSelectionCleared`. Playlist and Queue: `_selectedSet.Clear()`.
- [ ] **Step 4: Build and run the unit suite** (`HardCodedTextRuleTest` must pass). Check by hand: the X appears only while something is ticked and clears the ticks on all four pages.

---

### Task 4: The Update button beside Upload

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Pages/Library.razor`
- Modify: `Noxy.NET.MediaPlayer.App/Resources/AppTexts.resx` (the `LibraryUpdateAllFiles` comment only: it now describes a button, not a menu item)

**Interfaces:**
- Consumes: `ILibraryActionService.UpdateAllFiles() : Task<BulkResult>`, `GetDisabledReason(LibraryActionEnum.UpdateFileMetadata) : string?`, `AppTexts.LibraryUpdateAllFiles` ("Update all files ({0})"), `Current.OutdatedSet`.

- [ ] **Step 1: In the Library page's `ButtonList`**, after `UploadMediaButton`, render an outline `Button` (icon `edit_note`, text `string.Format(AppTexts.LibraryUpdateAllFiles, Current.OutdatedSet.Count)`) only while `Current.OutdatedSet.Count > 0`. It is disabled with the reason as `title` when `GetDisabledReason(UpdateFileMetadata)` returns text.
- [ ] **Step 2: Its click handler** awaits `UpdateAllFiles()`, shows `ServiceToast.ShowError(exception.ToActionMessage())` on an exception, and a warning toast `string.Format(AppTexts.BulkFailed, result.FailedIDList.Count, result.Message).Trim()` when `FailedIDList` is not empty (the same handling `LibraryContextMenu.Show` has).
- [ ] **Step 3: Build and run the unit suite.** Check by hand: with an outdated file the button shows with the count and writes the tags; with none it is absent.

---

### Task 5: The playing highlight

**Files:**
- Create: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/PlayingIndicator.razor` and `PlayingIndicator.razor.css`
- Modify: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/MediaFileTable.razor` and `MediaFileTable.razor.css`
- Modify: `Pages/Library.razor`, `Pages/Playlist.razor`, `Pages/Organise.razor`

**Interfaces:**
- Consumes: `PlayingKey.From`, `PlayingRows.KeysOf` (Task 1).
- Produces: `MediaFileTable` parameters `[Parameter] public IReadOnlySet<Guid> PlayingSet { get; set; }` (row keys that are the playing song; default empty) and `[Parameter] public bool IsPlaying { get; set; }`; `PlayingIndicator` with `[Parameter] public bool IsPlaying`.

- [ ] **Step 1: `PlayingIndicator`**: three vertical bars (the equalizer); animated while `IsPlaying`, still (paused height) otherwise; sized by `--size-icon-md`-style tokens already used in the app; `aria-hidden`.
- [ ] **Step 2: `MediaFileTable`.** A row in `PlayingSet` gets `data-current="@(PlayingSet.Contains(entry.Row.Key))"` (the same attribute style `QueueList` uses). In the title cell it renders a `PlayingIndicator` positioned over the album art. CSS: `.row[data-current]` makes the title (`.name`) `var(--color-theme)` and bold (as the Queue's current row does) and dims the art slightly under the indicator. No scrolling.
- [ ] **Step 3: The pages.** In Library, Playlist and Organise: `@inject IStateSelection<FeaturePlayerState, PlayingKey> StatePlaying`, `StatePlaying.Select(x => PlayingKey.From(x.Snapshot))` in `OnInitialized` (the LewdFilter `BlockEditor` shows the pattern), and a `PlayingSet` computed with `PlayingRows.KeysOf(StatePlaying.Value, RowList.Select(x => (x.Key, x.MediaFile.ID)))`, recomputed only when the `PlayingKey` or the row list changes. Pass `PlayingSet` and `IsPlaying="StatePlaying.Value.IsPlaying"` to `MediaFileTable`.
- [ ] **Step 4: Build and run the unit suite.** Check by hand, on a library of several thousand songs: the playing song's title is accent-coloured with the equalizer over its art; pausing stills the bars; skipping moves it; scrolling is not touched; the table does not re-render on each position tick (no visible lag while a song plays); a playlist with a repeated song highlights the exact entry when played from that playlist.
- [ ] **Step 5: `git add` the new component files** (no commit).
