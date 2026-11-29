# Row selection

## Intent

The Library, Playlist, Organise and Queue pages each let the user tick rows, and each carries its own copy of the rules: tick a row, tick all shown rows, clear, drop the ticks of rows that are gone, count the ticked rows the search hides, and list the ticked
keys in page order with the hidden ones last. Library and Organise keep them in Fluxor reducers (`FeatureLibraryReducers`, `FeatureOrganiseReducers`), Playlist and Queue in page fields. Organise adds a limit on how many rows can be ticked
(`PresentationConstants.OrganiseSelectionLimit`). A rule fixed in one place is not fixed in the others.

This makes the selection one concept, `RowSelection`, that the four places use. It is the first step towards thin wrapper components for each table (`QueueMediaFileTable` and the like), which are a separate project.

## Goals

- One class holds the rules of a selection, with unit tests, and the four places use it.
- The page holds the selection and passes it down to its table and its menu, as it does now. The header's clear changes the page's selection, and the table follows.
- The behaviour the user sees does not change.

## Non-goals

- The wrapper components and the table header component. They come after this.
- Changing what the selection is for: the context menus, `MediaFileHeader` and the tables keep their parameters (`SelectedSet`, `SelectedKeyList`, counts), which they get from the selection.
- Shift-click ranges or other new ways of ticking.

## Design

`RowSelection` is an immutable value in `Noxy.NET.MediaPlayer.Presentation/Models/`. A change returns a new selection, so it works as Fluxor state and as a page field, and a component can tell by reference that it changed.

- `static RowSelection Empty`, and `static RowSelection WithLimit(int limit)` (an empty selection that can hold at most `limit` keys). Without a limit it is unbounded.
- `IReadOnlySet<Guid> KeySet`, `int Count`, `bool Contains(Guid key)`.
- `int? Room`: how many more keys fit, or null without a limit.
- `RowSelection Toggle(Guid key)`: ticks an unticked key and unticks a ticked one. A key that does not fit (no room) is not added.
- `RowSelection ToggleAll(IReadOnlyList<Guid> shownKeyList)`: when every shown key is ticked it unticks them, otherwise it ticks the shown keys that are not ticked, in order, until the limit. Keys that are not shown are never touched.
- `bool IsAllSelected(IReadOnlyList<Guid> shownKeyList)`: true when there are shown keys and all are ticked.
- `int HiddenCount(IReadOnlyList<Guid> shownKeyList)`: the ticked keys that are not shown.
- `List<Guid> OrderedKeyList(IReadOnlyList<Guid> shownKeyList)`: the ticked shown keys in the order shown, then the ticked hidden keys.
- `RowSelection Keep(IEnumerable<Guid> keys)`: drops the ticked keys that are not among the keys (rows that were deleted or removed).
- `RowSelection Clear()`: empty, with the same limit.
- `static RowSelection Of(IEnumerable<Guid> keys, int? limit = null)`: a selection with these keys ticked (for tests and for restoring).
- `int NewKeyCount(IEnumerable<Guid> keys)` and `bool CanAdd(IEnumerable<Guid> keys)`: how many of the keys are not ticked yet, and whether all of those fit. Organise uses them to warn before "select all" ticks only some rows.

The Organise action `ActionOrganiseVisibleSelected` loses its `IsAllSelected` field: the selection works that out itself.

A key is whatever the page tells its rows apart by (a media file ID in Library and Organise, a playlist entry ID in Playlist, a queue item ID in Queue).

### Where it is used

- **Library and Organise:** `FeatureLibraryState.SelectedSet` and `FeatureOrganiseState.SelectedSet` become a `RowSelection` (Organise with `OrganiseSelectionLimit`). The reducers call it instead of working on the set. `SelectionRoom` and `AllVisibleSelected`
  come from it.
- **Playlist and Queue:** the `_selectedSet` field becomes a `RowSelection` field, and the toggle, toggle-all, clear and keep code calls it.
- **Components that take a set** (`MediaFileTable`, `QueueList`, the three context menus, `MediaFileHeader`) keep their parameters; the page passes `selection.KeySet` and the ordered list.

## Constraints

- Pre-production: no compatibility with the old state shape.
- A hidden ticked row is never lost by ticking all or by the search; only `Keep` and `Clear` drop keys.
- One class per file; the class has the behaviour, it is not a bag of static helpers.

## Approaches considered

1. **A value object with the rules (chosen).** One immutable class, used as Fluxor state and as a page field.
2. **A mutable class on each page and a copy in Fluxor.** Simpler to write, but Fluxor state must not be mutated, so Library and Organise would need a second form.
3. **Extension methods on `HashSet<Guid>`.** Least code, but the limit and the ordered list have nowhere to live, and it is the loose helper this is meant to avoid.

## What is left to the builder

- Whether `ToggleAll` and `Toggle` return the same instance when nothing changes (so a component can skip a redraw).
- How `Keep` is called from each place (a reload of the library, a playlist refresh, a queue change).
- The warning when the limit is reached stays in the Organise page: it checks `Room` before a tick, as it does now.

## Testing

- Unit tests for `RowSelection`: toggle on and off; toggle all when none, some and all are ticked; shown keys only (hidden ticks kept); the limit stops `Toggle` and `ToggleAll` and `Room` counts down; `Keep` drops gone keys; `OrderedKeyList` puts hidden keys
  last; `HiddenCount`; `Clear` keeps the limit; an empty shown list is never "all selected".
- The existing Library and Organise reducer tests keep passing with the new state shape.
- By hand: ticking, tick all (with and without a search), clear, and the Organise limit warning on all four pages.
