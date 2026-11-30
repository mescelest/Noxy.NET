# Artist, album and genre pages

## Intent

The user wants to browse by artist, album and genre: click a name in the Library, a playlist or the Queue and land on a page for it. The artist and genre pages are the song table filtered to that artist or genre. The album page is the same table in sections,
one per disc, in track order.

Two things came up on the way and are part of this work:

- The Queue's columns are `minmax(0, auto)`, so they resize as the virtualized list scrolls. The Library and Playlist have fixed columns the user can resize and hide.
- The Library and Playlist should share one column layout preference. The Queue gets its own.

## Goals

- `/artist/{Id}`, `/album/{Id}` and `/genre/{Id}` pages that look and work like the Library and Playlist pages: header (name, counts, search, Play, row menu), the shared `MediaFileTable`, selection, context menu and double-click to play.
- Every artist, album and genre name in the Library, Playlist and Queue tables is a link to its page.
- The album page groups rows into sections: one per disc, sorted by track number, then a last section for tracks with no track number.
- One shared column layout for all `MediaFileTable` pages. A separate layout for the Queue, with fixed and resizable columns.

## Non-goals

- No album header with cover, year or artists. The album page's header is the same as the other pages'. The user said it should otherwise look like Library and Playlist.
- No sorting by column on the album page: its order is the point.
- No new database tables or queries (see Data). The new initial migration the user allowed is only for when a stored query turns out to be needed.
- No Android work (Windows first).
- No migration of saved column widths (pre-production).

## Anti-goals

- Library and Playlist must behave exactly as they do now: same columns, selection, sorting, drag reorder in the playlist, context menus.
- A click on a name link must not select the row, start playback (double-click) or open the context menu.
- Rows and headings keep a fixed 48px so the virtualized scrolling stays correct.

## Approaches

1. **Give `MediaFileTable` optional section headings. Chosen.** The row list can hold heading entries, each 48px like a row, as the Queue's dividers are. The columns, resizing, selection and context menu stay shared by all five pages. The cost is changing a
   table two pages already use, so Library and Playlist need checking.
2. A separate album table copied from `MediaFileTable`. Rejected: two tables to keep in step, and the shared column layout gets awkward.
3. One `MediaFileTable` per disc. Rejected: every disc would repeat the column header, with its own virtualization and select-all, so it would not look like one table.

The user chose 1.

## Design

### Column layout (shared and Queue)

- `TableKindEnum` becomes `MediaFiles` (shared by Library, Playlist, Artist, Album, Genre) and `Queue`. `Library` and `Playlist` are removed. The kind is named by the builder; the user did not choose the name.
- Storage keys, reset and restore actions, and `DeviceResetService` already loop over the enum, so they follow. Old saved `Library` and `Playlist` layouts are not carried over.
- `TableLayout` is reused for the Queue. The Queue has no Genre, Year or Added column and no hide menu. Its columns are Select, State, Title, Artist, Album and Duration, and Artist and Album are resizable with the same limits as in `MediaFileTable`.
- `QueueList` takes its grid template from its `TableLayout` (`ToGridTemplate`), as `MediaFileTable` does, instead of `--table-columns-queue`. The resize handles are the same mechanism as the table's. `--table-columns-queue` is removed.
- `TableLayout` gets a default for the Queue (the shown set above); `TableLayout.Default` stays the default for `MediaFiles`.

### Section headings in `MediaFileTable`

- The table's row list entries are either a row (`MediaFileTableRow`) or a heading (text). A heading spans every column, is 48px high, is not selectable, draggable, clickable or playable, and is styled like the Queue's divider (muted label, upper case).
- Selection, "select all", keyboard and play work on rows only. Headings are skipped. Counts in the header count tracks, not headings.
- Library, Playlist, Artist and Genre pass rows only, so they look as they do now.

### Pages

All three follow `Playlist.razor`: page-local sort, search and selection, forgotten when the page is left, and a "gone" message when the artist, album or genre no longer exists (deleted or merged on another device).

- **Artist** and **genre**: the media files that have this ID in `ArtistIDList` or `GenreIDList`, taken from `FeatureLibraryState` on the client. Sortable and searchable like the Library.
- **Album**: the media files with this `AlbumID`.
    - Sections: one per disc number, in order, then "Other tracks", at the end, for files without a track number.
    - A file with a track number but no disc number is in Disc 1.
    - Inside a disc: by track number, then title. Inside "Other tracks": by title.
    - Disc headings are shown only when the album has more than one disc; with one disc the rows follow directly, still in track order, and "Other tracks" is still headed when it has rows.
    - No column sort. Search narrows the rows, and sections left with no rows are hidden.
- Header: name (the artist, album or genre name), counts, search, Play, the row context menu. No upload button. The album page has no artwork header.
- The row context menu is the Library's (`LibraryContextMenu`).

### Playing

- Playback is a queue source that every device rebuilds from a query (`QueueSourceService`): `Library` (sort, search) and `Playlist`. It is synced between devices and driven remotely by player commands (`PlayLibrary`, `PlayPlaylist`). A stored list of IDs
  would not fit that, so the new pages add queue sources that are queries too.
- `QueueSourceKindEnum` gets `Artist`, `Album` and `Genre`. `ResponseQueueSource` gets `MetadataID` (`Guid?`, the artist, album or genre). They behave like `Library` for keys and new items (an item is its media file).
    - Artist and genre: the media files with that ID, filtered by `Search` and ordered by `Sort` and `Descending`, as the Library does.
    - Album: the media files of the album in album order (the same order as the page: disc by disc, "Other tracks" last), narrowed by `Search`. `Sort` and `Descending` are ignored.
- A new player command `PlayMetadata` (source kind, `MetadataID`, media file, sort, descending, search) and `StartMetadata` on `IPlayerService` and `IPlaybackControlService` start them, locally or on another device, as `PlayLibrary` does.
- The disc and track ordering is one pure class in Presentation, used by both the album page and the album source, so the page and the queue always agree.
- Songs added to the artist, album or genre while it plays are not added to the queue (only the Library source does that today). Songs removed from the library leave the queue, as they do now.
- Play in the header starts at the first row; a double-click starts at that row.

### Links

- `NameListCell` takes items that carry the kind of metadata (artist or genre) and renders each name as an `<a>` to its page, separated by ", ". The "show all" popover lists links too. A click on a link stops propagation of click, double-click and context menu
  to the row.
- The Album cell in `MediaFileTable` links to `/album/{AlbumID}` when the file has an album.
- The Queue's artist and album cells link the same way. The Queue row does not carry the artist or album IDs today, so `QueueList` looks the media file up (`MediaOf`) for `ArtistIDList` and `AlbumID`, and uses the Library's artist map for names.
- Text that is cut with an ellipsis stays cut. A link looks like text until hovered (underline on hover), so the table does not look busy.

### Data

- The media files, artists, albums and genres are already in client state (`FeatureLibraryState`, `FeatureMetadataListState`). The pages filter and sort on the client. No new database query.
- Album title and artist names come from the metadata list for the page title. The album page's name is the album title.

## Constraints

- Follow the existing conventions: one class per file (Fluxor state may share), floats compared with a tolerance, no new CSS variables without asking, match existing controls, and "song" wording in the mediaplayer UI text.
- Do not commit. New files are added with `git add`.
- Tests are run per `reference_running-tests-and-app-build` (`dotnet run -- -class`, build the App into a scratch folder).

## Left to the builder

- Names: the `MediaFiles` kind, the heading entry type, the text of "Other tracks" and "Disc N" (resource strings).
- Whether the heading entry is a new record or `MediaFileTableRow` gets an optional heading.
- Whether `TableLayout` needs a per-kind allowed-column set or the Queue simply passes its own default and has no hide menu.

## Calls made without the user (to check while reading)

- Albums with one disc show no "Disc 1" heading.
- A track with a track number but no disc number is in Disc 1.
- Name of the last section: "Other tracks".
- The Queue has no hide-columns menu, only widths.
- The pages' sort, search and selection are page-local, as in Playlist.
- Links look like text until hovered.
