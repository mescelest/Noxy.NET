# Library colors as a table (design)

## Intent

In the Magpie library, the Colors list is hard to scan: the "Used / Not used" text and the type label sit at the end of a flexible row, so their width follows their text and the columns never line up. The user wants a table like the media player's, and a way
to narrow the list by type.

## Goals

- The Colors tab is a real table: header row, fixed columns that line up in every row.
- Columns: value (swatch and text), name, usage, type, menu.
- Sub-tabs over the table: All, Text, Border, Background. The Type column is shown on All only.
- Headers sort (name, type, usage) the way the media player's tables do.

## Non-goals

- Blocks, Groups, Filters and Trash lists keep `LibraryRow`.
- The Inspector's `ColorTable` (right-hand panel) is unchanged.

## Anti-goals

- No second copy of the row logic (name link, publication status, rename, duplicate, delete, menu): one source shared with `LibraryRow`.
- No columns that change width with the text in them.

## Approaches

- **A. Shared table pieces (chosen).** Build on the grid table the media player uses (`SortHeaderCell`, `TableLayout`, a list query for search and sort). Real header cells, sorting, same look. Costs pulling the row's behaviour out of `LibraryRow`.
- B. Fixed widths on `LibraryRow`. Smallest change, but still card-like, no header, no sorting.
- C. Hand-made CSS grid. Same look as A but duplicates what the shared table does.

## Decisions (the user's)

- Approach A.
- Four sub-tabs: All, Text, Border, Background.
- Type column on All only.

## Builder's calls (to check)

- Sub-tab goes in the address like the main library tab, so an editor leads back to it.
- Usage keeps the `UsageHint` popover; its cell gets a fixed track so the "?" lines up.
- Search box and count stay in the list head and apply to the active sub-tab.
- Default sort is the library's own order (type order, then list order); a header click sorts, a second click flips.
- New color (+) on a type sub-tab adds that type; on All it keeps the type menu.

## Left to the builder

Track widths, the shared home of the row's menu and dialogs, and tests for the query (filter by type, sort).

## Built

Done 2026-12-23. The unit tests (5737) pass and both Windows apps and the Android app build. The screens have not been looked at.

- The sort pieces are shared now: `TableSort` and `SortKey` in `Noxy.NET.Shared`, `TableSortDirection` and `SortHeaderCell` in `Noxy.NET.Shared.UI`.
- `ColorListQuery`, `ColorListRow`, `ColorTab` and `FilterLocation.ColorTabPath` in `Presentation`; the sub-tab is `?type=` in the address.
- `LibraryItemMenu` is the menu and dialogs of an item, shared by `LibraryRow` and the table row.
- `LibraryColorTable` keeps `LibraryList` as its shell: `LibraryList` takes a `Table` in place of its rows and an `EmptyTitle`.
- A header click goes ascending, descending, then back to the library's order, as in the media player.
