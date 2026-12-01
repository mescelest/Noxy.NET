# Global search

## Intent

The user wants to find a song, artist, album or playlist from anywhere in the app with the keyboard, without first going to the right page. One box, opened by a hotkey, searches everything by name. Searches the user wants to keep working with can be moved to a
Search page, where they stay for the rest of the session.

## Goals

- A **search box** (an overlay over any page) opened by a hotkey. Default **Ctrl+K**, changeable by the user.
- It searches **songs, artists, albums and playlists by name**, and shows them in groups.
- A **Search page** in the sidebar holds the searches the user chose to keep, as tabs, each with full results.
- Searching waits for a short pause in typing (a **debounce**), so a fast typist does not search on every key.
- One search service produces the results for both the box and the page, so they always agree.

## Non-goals

- Searching lyrics. The user decided against it.
- Searching on the server. Everything searched is already held in the app.
- Keeping search tabs across app restarts. They live for the session only.
- The hotkeys guide in Settings (still a separate piece, see the hotkeys design).
- Genres as a result group. Cheap to add later *(my call: not asked for)*.

## Anti-goals

- A box that opens while a dialog is open, or a hotkey that fires twice because two parts of the app listen for it.
- Quick searches (opened and dismissed) showing up on the Search page. Only searches the user sends to the page are kept.
- The box and the page giving different results for the same query.
- A stale result: results from an earlier query replacing the ones for the current text.
- A hotkey the user can set that clashes with Space or the media keys.

## Constraints

- The library, the metadata (artists, albums, genres) and the playlists are already held in state (Fluxor features); search reads from those and makes no server call.
- Hotkeys are declared in one list (`HotkeyActionEnum`, `HotkeyScopeEnum`, see the hotkeys design). The search hotkey joins it as a new action.
- Settings go through the setting catalog; tunable behaviour is a user setting, not a constant.
- Songs on the Search page use the existing media table, so selection, row menus, sorting, columns and playing behave as on the Library page.
- UI text says "song" (mediaplayer wording). Repository conventions apply (one class per file, no magic strings, interfaces in `Interfaces`, enum names end in `Enum`, texts in `AppTexts` or `PresentationTexts`). Never commit; `git add` new files.

## Approaches

- **A. A search service over the existing state (chosen).** One service takes a query and a limit and returns grouped results. The box asks for a short list per group, the page asks for all. Scans on each search; the debounce keeps that cheap, and a cache can
  be added later without changing callers.
- **B. A separate pre-built search index.** Faster on huge libraries, but it must stay in sync with every edit, merge, upload and sync. Rejected: too much upkeep for speed a personal library does not need.
- **C. Search on the server.** A request per search adds lag and fails with a poor connection. Only worth it for lyrics, which are out of scope. Rejected.

## Design

### Build order

Three parts, each usable on its own: (1) the search service and the box with a fixed default hotkey, (2) the Search page, (3) the settable hotkey.

### The search service

- A service in Presentation with a method taking the query and a per-group limit (or none) and returning a result: four lists (songs, artists, albums, playlists), each entry carrying what it needs to show and act on (identity, the name, a second line such as
  the artist for a song).
- Matching ignores case and accents. A name that **starts with** the query ranks above one that only **contains** it; within a rank, sort alphabetically *(my call)*. A blank query returns nothing.
- It reads the current state at call time, so edits show up on the next search.
- The ranking and the matching rules live in one place (the service), not in the box or the page.

### The debounce

- The box and each tab's query field wait for a pause after the last keystroke before searching. The delay is a user setting, default 300 ms, in the settings catalog. A newer query cancels an older one in flight, so only the latest result is shown.

### The box

- A centered overlay with a text field and the grouped results (Songs, Artists, Albums, Playlists), at most five per group *(my call)*; empty groups are not shown. The first result is selected when results arrive.
- Opens from the hotkey on any page, also while a text field is focused; it does not open while a dialog is open. Esc closes it. Opening it again while open focuses the field.
- Up and down move through the results across groups. Keys on the selected result:
    - **Enter**: artist, album or playlist opens its page; a song plays *(a song has no page of its own)*.
    - **Shift+Enter**: artist, album or playlist plays it. On a song it plays, like Enter.
    - **Ctrl+Enter**: a song is added to the queue.
    - **Alt+Enter**: "show results in page" (below).
- Clicking a result is the same as Enter.
- Playing a song from the box starts the Library queue at that song, as a double-click on a row does (decided with the user: a queue of one would stop after the song and needs a new queue source; Ctrl+Enter already adds a song without touching what plays). It
  goes through the existing playback and queue services, so it also works while this device controls another one.
- The box closes after a result is acted on, except for add-to-queue, which stays open so several songs can be queued *(my call; the builder may find it awkward and change it)*.

### Context menus on results

- Every result has a context menu, in the box and on the Search page, so the user can do more than open or play: add to the queue, edit, add to a playlist and so on. It opens with a right-click; in the box also with the Menu key or Shift+F10 on the selected
  result; on the page rows also with the "⋯" button (`RowMenuButton`) that other rows have. The box stays open while a menu is open, and Esc closes the menu first.
- **Songs** use `LibraryContextMenu` with the one song (it has edit, add to playlist, delete, export and so on). **Playlists** use `PlaylistContextMenu`.
- **Artists and albums** have no menu yet, so one is added for them *(my call on the items; the user may change them)*: Open, Play, and Edit (the existing `MetadataItemDialog` with the item's ID). Nothing destructive.
- Once the song page exists (`2026-12-01-song-page-design.md`), "Edit" on a song goes to that page and "Open" on a song result opens it.

### Show results in page

- The box has a last row, "Show results in page", reachable with the arrow keys and by Alt+Enter. It creates a tab on the Search page with the current query, closes the box and opens the page.

### The Search page

- A "Search" entry in the sidebar. The page has a tab strip with a close button per tab and a "+" for a new empty tab. Each tab holds its own query field and shows the full results below it: songs in the media table, artists, albums and playlists as the app
  already shows them elsewhere (cards or lists, builder's choice by what exists).
- The tabs are part of the app state, so leaving the page and returning keeps the tabs, the queries and the selected tab. They are not saved: a restart clears them.
- Closing the last tab leaves an empty page with a search field *(my call)*.
- The page's query fields use the same debounce and the same service as the box, with no per-group limit.

### The settable hotkey (part 3)

- The hotkeys list gets a `Search` action with Ctrl+K as the default binding. A setting "Search hotkey" shows the current combo; clicking it and pressing a combo records it. Escape cancels the recording. The combo must contain at least one modifier *(my call:
  a bare letter would steal typing)*, and is refused when it equals Space or a media key, or another declared binding. The refusal says which binding it clashes with.
- The recording field is a new generic control in `Noxy.NET.UI.Shared` (`Elements/HotkeyInput`, with its own spec under `docs/specs/shared/`): it shows a combo, records the next combination on click, cancels on Escape, and takes `Value`/`ValueChanged` and an
  `Error` like the other form controls. It knows no rules; the clash and modifier checks above stay in the media player, which passes the refusal message in as `Error`.
- The user's choice is stored like other user settings. A "reset to default" returns it to Ctrl+K.
- The page script that watches keys reads the current binding, so changing it takes effect without a restart.

### Tests

- The service: starts-with ranks above contains; case and accent insensitive; per-group limit; blank query returns nothing; each group is searched.
- The debounce and cancellation: two queries typed quickly search once; a late older result does not replace a newer one.
- The state of the Search page: adding, closing and selecting tabs; the tabs survive navigation.
- The hotkey setting: refuses a clash with Space and the media keys, and a combo with no modifier; the default is restored by reset.
- By hand (the user runs them): the box opens from several pages and from a focused text field, not with a dialog open; each Enter variant on each kind of result, including while controlling another device; the page keeping its tabs when navigating; changing
  the hotkey takes effect at once.

## Left to the builder

- Whether the box and the page share one results component or two.
- How the overlay is hosted, and how it detects an open dialog (as the Space hotkey already does).
- Exact visual design of the box and the tab strip, following `docs/UI-GUIDE.md` and reusing existing controls.
- The shape of the result model, and which existing cards or lists the page reuses for artists, albums and playlists.
- How a combo is recorded in the browser layer and compared with the declared bindings.
