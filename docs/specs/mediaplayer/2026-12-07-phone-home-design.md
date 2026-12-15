# Phone Home page

## Intent

The phone app has no home page: it opens on the song list. The user wants it to open on a Home with a "Continue where you left off" block and the playlists played recently. This is the first screen of the phone design pass.

## Goals and non-goals

- Goals: the Home page below, touch-first, working offline.
- Non-goals: restyling other screens, recently added or most played songs, any change to the Windows Home page.
- Anti-goals: anything that depends on mouse-over; a stray tap on a playlist changing what plays.

## Approaches

- **Phone components on the shared Home logic (chosen).** `IHomeService` already provides both parts from the local copy.
- Reuse the Windows `ContinueCard` and `PlaylistCard`: laid out for a wide screen and a mouse, and the phone has its own UI by design (`2026-12-05-android-client-design.md`).

## Design

Layouts were compared as mockups; the user chose each of these:

- A small header "Continue where you left off", then a card: a small album cover with a faint play arrow always showing in its middle; to the right the song title (one line, ellipsis), and under it the artist (ellipsis) with the time next to it.
- A header "Recently played", then one row per playlist: coloured tile, name, number of songs, play button.

Proposed by Claude and approved by the user:

- Home is a new first tab (Home, Library, Queue, Settings) at `/`. The song list moves to its own route under Library.
- The time reads position / length, for example `2:14 / 3:48`.
- Tapping anywhere on the Continue card resumes. Tapping a playlist row opens it; only its play button starts it, and then opens the full player.
- The mini player shows on Home as everywhere else, also under the Continue block (the user, after trying it: it is always visible).
- With nothing to continue, the block and its header are gone.
- With no playlists, a short message and a "New playlist" button, as on Windows.
- Six playlists at most, as on Windows (`PresentationConstants.HomeRecentCount`).
- A song without album art shows a plain tile with a music note.

## Constraints and what changes underneath

- `ContinueInfo` also carries the album ID and the song's length, filled by `HomeService`.
- The phone needs an album art component; `IArtService` is shared.
- The page only composes components. It reloads when sync or the player changes, as the Windows Home does.
- New CSS variables (for example for the arrow's backdrop) are asked about first.

## Left to the builder

Component breakdown, the new song list route, exact sizes (starting point: a cover of about 3rem).

## Built

Home is the phone's start page; closing the full player goes there. The mini player follows whether Home shows the continue card (`ContinueCardPresence`), not the route.

**Open.**

- Not checked on the phone, among other things the arrow over the cover.
- Overlapping Home reloads can leave a stale Continue card (Windows Home does the same).
- `AlbumArt` can show a slow load for the previous album (Windows does the same).
