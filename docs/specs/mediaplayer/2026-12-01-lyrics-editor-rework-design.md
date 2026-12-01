# Lyrics editor rework — design

## Intent

The lyrics editor (`LyricsEdit`) and the lyrics list (`LyricsOrganise`) work but feel heavy to use. The editor has controls that are not needed (drag handle, timing block, unsaved label, length field) and some that are in the wrong place (stamp button,
delete). It cannot play a song, so stamping means going to another page. The lyrics list cannot be searched or sorted. The goal is a lighter editor in which a song can be stamped without leaving the page, and a list that can be searched and sorted.

## Goals

- Lighter line rows with a context menu per line.
- Select lines and act on them in bulk (replaces the "shift all" block).
- Play a linked song inside the editor, with the app's player showing it as the current song, and put the player back as it was on leaving.
- Search and sort in the lyrics list.

## Non-goals

- No change to the LRC format, the server, or the saved data. No new settings.
- No Android work (Windows only for now).
- Author and Made by both stay.
- No Move up / Move down in the line menu (dragging covers it).

## Constraints

- Follow `docs/UI-GUIDE.md`, the existing controls (checkbox, `ButtonList`, context menu pattern of `LyricsContextMenu`) and fixed row heights.
- Fluxor/state and one-class-per-file conventions as elsewhere. No new CSS variables without asking.
- New texts go in `AppTexts`.
- Pre-production: no fallbacks for old behaviour.

## Approaches considered (playback)

- **A. Temporary player (chosen).** `IPlayerService` plays a song outside the queue and restores the previous state afterwards. The queue and history are never touched.
- B. Insert the song into the queue and `JumpTo` it. This needs no new service code, but it pollutes history, syncs to other devices, and can leave the queue wrong after a crash.
- C. A separate audio element in the editor. The song would not be "current", so the player bar and the stamp key would disagree.

## Design

### Line row (`LyricsEditorLine`)

Left to right: selection checkbox · stamp (ghost icon, disabled without a song, with the current tooltip) · time field · text · ⋮ menu button.

- **Drag handle:** removed. The row itself is the drag handle (`SortableList.HandleClass` is the row's class). `SortableList` already follows the mouse with a 4 px tolerance, so a press that moves less than that is still a click on a checkbox, button or the
  text. The builder checks that a drag that starts on the text input does not fight text selection while the input is open (for example by excluding the open input from the handle).
- **Time field:** the −/+ buttons sit inside the field's border. The field is the same component (`LyricsTimeInput`) with new styling; wheel and Shift-for-fine behaviour stay.
- **Text:** the text takes all the remaining width, and the whole slot is the click target, not just the glyphs. Editing opens the input, and the input fills the slot to the end of the row. Leaving the input (blur) or pressing Enter commits and goes back to
  the span. Escape cancels, as now. An empty line still shows the placeholder.
- **Overflow:** the row, the text slot and the sidebar fields use `min-width: 0` so that long text or the narrow sidebar never overflows. Long text in the span is ellipsised.
- **Menu (⋮ and right click):** a new `LyricsLineContextMenu`, built like `LyricsContextMenu` and resolved with `SelectionTarget.Resolve`, as in the library: a right click (or ⋮) on a selected line acts on every selected line, one on an unselected line acts on
  that line alone. A single target (an unselected line, or exactly one line selected) shows Insert before · Insert after · Paste before · Paste after · Clear time · Delete. Several targets show Shift · Clear time · Delete, because a position for insert and
  paste is ambiguous. Delete is the destructive item. Insert adds an empty line open for typing. Paste opens the existing paste dialog and puts the lines at the chosen position (`LyricsDraft.Paste` already takes an index). Shift opens a small dialog asking for
  seconds (the parsing of today's shift box: signed, decimals, a comma allowed).

### Selection

`RowSelection` is reused for the checkboxes, with a select-all above the lines and the count with a clear button in the page header, as in the lyrics list. There is no bulk bar of buttons: every action on the selection is in the context menu. The "Timing"
block of the sidebar and the whole-lyrics `Shift` are removed. `LyricsDraft` gets shift and clear-time for a set of keys. The existing `ShiftAll` is removed if nothing else uses it.

### Header

- "Not saved" label removed (the Save and Discard buttons already show the dirty state by being enabled).
- Discard becomes the Warning status.

### Sidebar

- Details and file info stay. The Length field is removed from the UI. `LyricsDraft` keeps whatever it does with the header on a round trip, and the builder checks that removing the field does not drop a `[length:]` header from a saved file.
- Songs: the Link button first, then up to three song names, then "… and X more songs" when there are more. Each shown song has a play/pause button for the temporary player. The song names stay muted artist/title as now.
- Every field is full width and does not overflow.

### Temporary player

New on `IPlayerService`:

- `Task PlayTemporary(Guid mediaFileID)`: remembers, once, the state to restore (the current queue item, its position, whether it was playing), then loads and plays the song. While a temporary song is active, `Current` returns an item for it that is not in the
  queue, so the player bar, `IsDisabled` and the stamp use the temporary song. Pause, Resume and Seek work on it. Playing another song from the editor swaps the temporary song without changing what is remembered.
- `Task EndTemporary()`: stops the temporary song. If a queue item was current it is loaded again, paused, and seeked to the remembered position, which is the user's choice (not resumed, not playing). If there was no current item the player ends up empty.
- `bool IsTemporary { get; }` (and the temporary song's `MediaFileID` readable) for the editor's play buttons.

While temporary: the queue is frozen. Next, Previous and the end of the song do not touch it (at the end the song stops at its end and stays loaded). Queue changes from other devices are applied to the queue as now, but they do not interrupt the temporary
song. If the remembered current item was removed meanwhile, `EndTemporary` loads the queue's current item at that time, paused, with no seek. Preloading the next queue item is off while temporary. The temporary state is local to this device and is not reported
to the live session.

The editor calls `PlayTemporary` from a song's play button and `EndTemporary` when the page is left (in `DisposeAsync`, also when navigation is cancelled by the unsaved-changes dialog only on actual leaving). The existing stamp reads `Position` and
`IsDisabled`, so it needs no change.

### Lyrics list

`LyricsList` gets sortable column headers (title, artist, album, type, songs: click toggles ascending/descending, with a direction indicator) and `LyricsOrganise` gets a search box above the list. Search is a case-insensitive "contains" over title, artist and
album. Both are in-memory over the loaded list. The selection keeps working on the shown rows. The default is title ascending. The upload button's text becomes "Upload" (the icon stays).

## Left to the builder

- Whether the sort and the search live in the page or in a small value object (prefer a value object with behaviour, per project preference).
- The Shift dialog and the icons for the menu items, using the existing components.
- Tests: unit tests for the `LyricsDraft` bulk operations, the list search/sort, and `PlayerService` temporary start/end (restore paused at the old position, queue untouched, removed-current case).
