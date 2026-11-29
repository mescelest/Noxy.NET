# Selection menu, update button and playing highlight (mediaplayer)

## Intent

Working with the Windows client showed that a right-click on a row ignores what is ticked: the bulk actions are only in the three-dots button in the header. Three changes make the lists behave the way people expect from a music app.

## What changes

1. **The right-click menu follows the selection.**
    - Right-click a ticked row: the menu acts on every ticked row.
    - Right-click an unticked row: the menu acts on that row only, and the ticks stay as they are.
    - Edit is offered only when the menu acts on exactly one song.
    - Applies to the Library, Organise, a playlist and the Queue (they share the same pattern, in `LibraryContextMenu`, `OrganiseContextMenu` and `QueueContextMenu`).
2. **The three-dots button is removed; an X clears the selection.** `MediaFileHeader` shows a clear-selection X next to the "N selected" count while anything is ticked. Each page clears its own selection.
3. **"Update all outdated files" moves out of the menu.** It becomes a button beside the Upload button on the Library page, visible only while files are outdated, labelled with the count. It uses the existing `UpdateAllFiles()`; the menu item and its helpers
   (`HasUpdateAll`, `IsTriggerDisabled`, the nothing-ticked branch) go. The per-song "Update file metadata" action, the outdated icon and the startup auto-update setting stay as they are.
4. **The playing song is highlighted in the Library, a playlist and the Queue, like Spotify.** Organise is not about playing music and shows nothing of it.
    - The title takes the accent colour.
    - The song's status icon (the download-state check) becomes a small equalizer while it plays and a pause icon while it is paused. A song that is still downloading or has failed keeps its own icon.
    - The row gets a bar of the accent colour along its start (an inset shadow, so nothing moves).
    - The list does not scroll by itself (the Queue keeps following the playing song, as it does today). The Queue shows the playing song the same way, through the shared `FileStatusIcon`.
    - Library: the row whose media file is the playing one.
    - Playlist: the exact entry when the queue was started from that playlist, otherwise every row with the same song.

## Goals

- The same selection rules on every list.
- Nothing about the playing song needs the Queue page open to see.

## Non-goals

- No change to the checkbox selection modes (Library keeps ctrl-click).
- No browser or Android work.
- No change to the Queue's scrolling to the playing song (its highlight now looks like the other lists, see below).

## Approaches

One sensible way for each part, so no alternatives were weighed. The convention for the menu is what Explorer and Spotify do. For the highlight, a full-row tint would be less like Spotify, and the equalizer over the art was chosen because the download-state
icon is too small to carry it.

## Decided in conversation

The menu rules above; the X replacing the dots; the update button next to Upload; the Spotify-style highlight. The equalizer first lay over the album art, and moved into the status icon after trying it: it was hard to see against the art.

## My calls (change them if you disagree)

- The update button shows only when something is outdated, labelled with the count (the existing `LibraryUpdateAllFiles` text).
- Right-clicking an unticked row leaves the selection untouched.
- Deleting from a ticked menu still clears the selection afterwards, as today.
- The new "clear selection" label goes into `AppTexts` (and its Designer file, which is edited by hand here).

## Left to the builder

How each page tells the table which row is current (from the player state), the equalizer's markup and CSS, and the tests (the menu's target rules are the part worth unit testing; the components have no test harness).
