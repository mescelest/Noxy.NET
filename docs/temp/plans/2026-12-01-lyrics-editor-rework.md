# Lyrics editor rework Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox syntax. Never commit; `git add` new files (project rule).

**Goal:** Lighter lyrics editor with a per-line context menu, selection, a temporary player to stamp against, and a searchable/sortable lyrics list.

**Architecture:** Pure logic goes into tested Presentation models (`LyricsDraft` bulk ops, `LyricsListQuery`) and `PlayerService` (temporary song). The Razor components only bind to them.

**Tech Stack:** C# / .NET 10, Blazor Hybrid, Fluxor, xUnit (`Noxy.NET.Test.UnitTest`).

**Spec:** `docs/specs/mediaplayer/2026-12-01-lyrics-editor-rework-design.md`

## Global Constraints

- Never commit; `git add` new files. One class per file. Float/time compare with tolerance. No new CSS variables. New texts in `AppTexts.resx` **and** `AppTexts.Designer.cs`.
- Spec decisions: single target menu = Insert before/after, Paste before/after, Clear time, Delete; several targets = Shift, Clear time, Delete. Temporary player restores the old song **paused at the old position**.

## Review Focus

- Shift on selected lines must not take a time below zero, and must skip lines with no time.
- Right click on an unselected line while others are selected acts on that line only.
- Ending the temporary player when nothing was current must leave the player empty, not throw.
- A temporary song that ends must not advance the queue.
- Searching hides selected rows but keeps their selection (existing `RowSelection` rule).

### Task 1: LyricsDraft bulk operations
**Files:** Modify `Presentation/Models/LyricsDraft.cs`; test `LyricsDraftTest.cs`.
**Produces:** `void Shift(IEnumerable<Guid> keys, TimeSpan delta)`, `void ClearTime(IEnumerable<Guid> keys)`, `int IndexOf(Guid key)`; `ShiftAll` removed.
- [ ] Tests: `Shift_MovesOnlyTimedLinesOfTheKeys`, `Shift_NeverGoesBelowZero`, `ClearTime_MakesLinesPlain`.
- [ ] Implement; remove `ShiftAll` and its tests.

### Task 2: LyricsListQuery
**Files:** Create `Presentation/Models/LyricsListQuery.cs`; test `LyricsListQueryTest.cs`.
**Produces:** `sealed record LyricsListQuery(string Search, LyricsColumnEnum? Sort, bool Descending)` with `List<ResponseLyrics> Apply(IEnumerable<ResponseLyrics>)` and `LyricsListQuery ToggleSort(LyricsColumnEnum)` (none → asc → desc → asc on another column); enum `LyricsColumnEnum { Title, Artist, Album, Type, Songs }`.
- [ ] Tests: search is case-insensitive over title/artist/album; each column sorts, descending flips; toggling same column flips, another column starts ascending; no sort keeps Title ascending.

### Task 3: Temporary player
**Files:** Modify `IPlayerService.cs`, `PlayerService.cs`; test `PlayerServiceTest.cs`.
**Produces:** `bool IsTemporary`, `Guid? TemporaryMediaFileID`, `Task PlayTemporary(Guid mediaFileID)`, `Task EndTemporary()`.
- [ ] Tests: queue untouched; restore paused at old position; nothing current ends empty; end of temp song does not advance; Next/Previous ignored while temporary.
- [ ] Implement per spec (remember state once; `Current` returns a non-queue item while temporary; no preload).

### Task 4: Lyrics editor UI
**Files:** `LyricsEditorLine.razor(.css)`, `LyricsTimeInput.razor.css`, `LyricsEdit.razor(.css)`, `LyricsEditorSidebar.razor(.css)`, create `LyricsLineContextMenu.razor`, `LyricsShiftDialog.razor`; resx + Designer.
- [ ] Row: checkbox, ghost stamp icon, time, text (blur commits), ⋮; row is the sortable handle.
- [ ] Menu per spec; shift dialog; selection and header count; remove Timing, Length, unsaved label; Discard = Warning.
- [ ] Sidebar songs: link button, 3 songs + "… and X more songs", play buttons using the temporary player; `EndTemporary` on dispose.

### Task 5: Lyrics list UI
**Files:** `LyricsList.razor(.css)`, `LyricsOrganise.razor`; resx.
- [ ] Sortable headers (`SortHeaderCell`), search box in the header centre, "Upload" text.

### Task 6: Verify
- [ ] `dotnet build` of App into a scratch folder, `dotnet run -- -class` for the touched test classes (see memory reference).
