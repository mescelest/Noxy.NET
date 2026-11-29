# Table columns: fixed widths and choosable columns

## Intent

Scrolling the Library or a playlist changes the width of the columns. The grid sizes its columns to fit (`minmax(0, auto)`, `max-content`) and the header and rows share it through a subgrid. `Virtualize` only renders the rows in view, so each column fits
whatever is on screen at that moment. The widths have to stop depending on the rows. The user also wants to choose which columns they see and how wide they are, per device.

This is the first of two projects. The second, the artist, album and genre pages, is designed separately. This one makes the Artist, Album and Genre cells ready for it, but adds no links.

## Goals

- Column widths do not change while scrolling, filtering or loading more rows.
- The user can drag a column's edge in the header to set its width.
- The user can choose which columns are shown from a right-click menu on the header.
- Both choices are kept per device and per table (Library and Playlist have their own) and come back after a restart.
- An artist or genre cell that does not fit ends in an ellipsis and a "…" button. The button opens a popover that lists every artist or genre of the song.

## Non-goals

- Organise keeps its fixed column set. The Queue keeps its own list.
- No reordering of columns, no linking of names (that is the pages project), no track number column.
- No syncing of the choices to the account. They belong to the device.

## Anti-goals

Anything that makes a column change width after the user stopped dragging it. That includes a narrower window, which may scroll the table sideways but must not squeeze a column the user set.

## Constraints

- Device choices go through `IDevicePreferenceStorage`, a string key/value store. The sidebar choice (`FeatureShellEffects`, `PresentationConstants.SidebarOpenKey`) is the pattern to follow: a Fluxor action restores at start-up, an effect stores on change, and
  a value that is missing or unreadable means the defaults.
- Pre-production: no compatibility with older stored values.
- Mediaplayer UI text says "song", not "media file" or "track".
- A new CSS variable is allowed, but ask first.
- `docs/UI-GUIDE.md` applies to the new menu and popover.

## Approaches considered

1. **Fixed px width for every column, horizontal scroll.** Stable, but a narrow window scrolls sideways and the Title cannot use free space.
2. **Fixed widths for all columns except Title, which takes the rest.** Chosen. There is no sideways scroll at normal window widths, and only a few numbers are stored.
3. **Stored shares of the width (fr).** Every column is adjustable, but dragging one column moves its neighbour, which feels unpredictable.

## Design

### Columns

| Column   | Default | Hideable | Width                              |
|----------|---------|----------|------------------------------------|
| Select   | on      | no       | fixed, not resizable               |
| State    | on      | yes      | fixed, not resizable               |
| Title    | on      | no       | takes what is left, with a minimum |
| Artist   | on      | yes      | resizable                          |
| Album    | on      | yes      | resizable                          |
| Genre    | on      | yes      | resizable                          |
| Duration | on      | yes      | resizable                          |
| Year     | off     | yes      | resizable                          |
| Added    | off     | yes      | resizable                          |

- `MediaFileTableColumnEnum` gets `Duration`. The order of the columns is the order of the enum and cannot be changed.
- Library and Playlist pass their `ColumnList` from the stored choice. The table's default list (used when none is passed) becomes the defaults above.
- Duration is shown as `m:ss`, or `h:mm:ss` from one hour. A song without a duration shows an empty cell.

### Widths

- The grid template is built from pixel widths: the fixed tracks of Select and State, `minmax(<title minimum>, 1fr)` for Title, and the stored (or default) pixel width for each other shown column. Every column has a minimum width so it cannot be dragged to
  nothing.
- A drag handle sits on the right edge of each resizable header cell. Dragging it changes that column only. The new width is stored when the drag ends.
- If the widths and the Title minimum are wider than the window, the table scrolls sideways.
- The `--table-track-*` and `--table-columns-library` variables for the Library are replaced by this. Only the queue's variable stays.

### Choosing columns

- A right-click on the header opens the existing `ContextMenu` with a checkbox for each hideable column and a "Reset columns" item. Reset removes both the stored widths and the stored choice for that table.
- Select and Title are not in the list.

### Storage

- One key per table (for example `tableLayout.library`, `tableLayout.playlist`), holding the shown columns and the width of each as JSON. A missing, unreadable or unknown value means the defaults.
- A Fluxor feature holds the layout of each table in state. This is the same shape as the sidebar. It restores at start-up and stores on change. A failed read or write is logged with the exception type only and does not stop the app.
- `DeviceResetService` already clears device preferences. It must clear these keys too.

### Names that overflow

- The Artist and Genre cells show their names joined, cut with an ellipsis (as the Title and Album cells already are).
- When the text is cut, a "…" button appears at the end of the cell. It opens a `Popover` that lists every name, one per line. When the text fits, no button shows. Overflow cannot be told by CSS, so the table measures the cell (JS interop, for example a resize
  observer). It measures again when the column width changes.
- The popover only shows names; clicking one does nothing until the pages project.

### Artists and genres come from the metadata state

The cells are built from entities, not from the joined strings, because the pages project turns each name into a link.

- The client already holds every artist, album and genre as `MetadataItem(ID, Name, ...)` in `FeatureMetadataListState`, kept in sync through the hub. `ResponseMediaFile.ArtistIDList` and `GenreIDList` are already in the order the cells show (heaviest first,
  then position). The cells look each ID up in that state. `FileTagService` already does the same for file tags.
- No change to `ResponseMediaFile`, the server or the database. The joined `Artist` and `Genre` strings stay, since the player, the queue and sorting use them.
- A rename shows in the table as soon as the metadata list changes, without reloading the songs.
- An ID that is not in the state (the list is not loaded yet) is left out of the cell.
- The album cell keeps showing `Album`, with `AlbumID` kept for the pages project.

## What is left to the builder

- The exact pixel widths, minimums and the maximum per column.
- The exact minimum and default widths, the drag-handle look, keyboard support for resizing, and the popover layout.
- Whether the measuring script is shared with other components.

## Testing

- The unit-test project cannot reference the MAUI App project and has no component-test library. So the logic lives in `Presentation` (layout model, grid template, name lookup, duration text, the Fluxor feature) and is unit tested there: defaults, hiding,
  resetting, a width below the minimum being raised, an unreadable stored value giving the defaults, and the grid template text.
- The table, the resize handle and the overflow button are checked by hand in the running app: scrolling a long Library does not move any column, dragging resizes one column, hiding and resetting work, and an overflowing artist cell shows the button and the
  popover.
