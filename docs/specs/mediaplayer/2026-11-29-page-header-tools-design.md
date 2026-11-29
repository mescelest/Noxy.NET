# Search and buttons in the page header

## Intent

On the Library, Playlist and Organise pages the search box and the buttons sit in a row of their own, inside the table, above the column headers. The page header above it is mostly empty to the right of the title and the counts. Two rows do the work of one,
and the table has less room for rows.

The search and the buttons move into the page header. The search is centered, with the title side and the button side taking equal room.

## Goals

- One row for title, counts, search and buttons; the table starts right under it, so it shows more rows.
- The search is centered in the header: the room left of it and the room right of it are always equal, whatever is in them.
- The Library, Playlist and Organise headers look the same.

## Non-goals

- The Queue, Home and Settings headers (the Queue's "Clear" button moves along with the new button size, see below).
- The selection counts, the ✕ and the selection menu stay where they are, after the title.
- No new search features, no new CSS variable.

## Design

```
Library   1,234 files · 3 selected  ✕  ⋯   [ Search…………… ]        [Upload] [Update all]
☐  ⬇  Title        Artist   Album   Genre   Duration
```

- **`PageHeader`** gets an optional `CenterContent`. With it, the header is a wrapping flex row of three parts: the `start` group, the search, and the `end` group. Each is at least `--size-column` wide. The two outer parts grow equally, so the search is
  centered; the search grows first, up to twice `--size-column`, and shrinks back to `--size-column`. When the three do not fit on one row they wrap (see below). Without a center, the header is as it is now (a flex row), so Home, Settings and the Queue do not
  change. The name and what follows it go in a `start` group, which is `display: contents` when there is no center, so its items are items of the row itself. The `end` group is right-aligned.
- **`MediaFileHeader`** passes `CenterContent` through, next to its existing `ChildContent` (the selection menu) and `EndContent`.
- **Pages:**
    - Library: search in the center; Upload and "Update all" at the end.
    - Playlist: search in the center; "Clear sort" (while sorted), Play, Upload and the ⋯ menu at the end.
    - Organise: search in the center; the filter badges at the end, wrapping inside that column when there are many.
- **`MediaFileTable`** loses its `ToolContent` parameter and the `.action-row` styles; its sticky header is only the column headers.
- **Narrow windows:** each of the three parts is at least `--size-column` wide, so when they do not fit on one row they wrap: first the buttons move to a row of their own, then the search, and each fills its row. There is no separate narrow rule.
- **Heights:** the row of the header is as high as a standard control (`--size-control-md`, 2.625rem, what the search box and the buttons are), and the padding around it gets smaller to pay for it: the top and the bottom padding are both `--size-gap-sm` (they
  were `--size-gap-lg` and `--size-gap-sm`). The header is 4.625rem (74px) high, against 4.75rem (76px) now, so every page keeps about its size and nothing shrinks to fit. `PageHeader` is shared, so Home, Settings and the Queue get the same numbers; the title
  stays centered in its row. The Queue's "Clear" button and the ✕ of `MediaFileHeader` no longer need a smaller control height, so the override of the ✕ button is removed.

## Constraints

- A new CSS variable needs approval first: the column widths of the grid are written as plain values in the stylesheet. The header padding uses the existing `--header-padding-start` and `--header-padding-end` of `PageHeader`, with other existing gap values.
- `::deep` selectors go down the whole tree with `>`.
- Mediaplayer text says "song" where it names things (no text changes expected).

## Approaches considered

1. **Wrapping flex row in `PageHeader` (chosen).** Equal growth of the outer parts gives the centering with no magic numbers, a minimum width on each part makes them wrap instead of squeeze, and it falls back to the current layout when there is no center. (A
   first version was a three-column grid; a grid cannot wrap its columns.)
2. **A flex row with a centered, absolutely positioned search.** The search stays centered, but it overlaps the title or the buttons when they are wide.
3. **A flex row with spacers.** The search is centered only when both sides happen to be as wide as each other.

## What is left to the builder

- The exact widths of the search column (`minmax(12rem, 28rem)` is a starting point).
- Whether the Playlist's end group needs to wrap to a second line at medium widths (it has the most buttons); check in the app.
- How the stacked narrow layout spaces its three rows.

## Testing

No logic to unit test. By hand, on Library, Playlist and Organise: the search is centered while the title or the buttons change width (select rows to lengthen the counts; sort the Playlist so "Clear sort" shows); the header height does not change when the ✕ or
"Clear sort" shows; a narrow window stacks the header; the Queue, Home and Settings headers look as before.
