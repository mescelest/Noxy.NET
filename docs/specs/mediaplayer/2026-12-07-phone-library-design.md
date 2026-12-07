# Phone library and bottom menus

## Intent

The user's design pass on the phone app: a Library that looks and reads like the Windows one, and menus that all slide up from the bottom in the style of the sidebar.

## Goals and non-goals

- Goals: the Library header, search and song rows; one bottom menu for songs, the player and sessions.
- Non-goals: building Search, sorting, selecting several songs, restyling queue rows or the playlist pages' buttons.
- Anti-goals: full lists of albums, artists or genres (the user never wanted them).

## Approaches

- **One bottom sheet component, replacing the right-hand panel (chosen).** Same animation, spacing and Android back everywhere.
- Restyling the dialog the song menu uses now: smaller change, but two kinds of menu remain and the slide and back handling would be built twice.

## Design

Library:

    ≡  Library                            ⇪
    [ 🔍 Search                           ]
    [art] ✓  Title                 3:42  ⋯
             Artist

- Upload is a ghost icon in the header. The tabs go. Search is a little larger.
- The Albums, Artists and Genres list pages are deleted. The page of one album, artist or genre stays, reached from a song's menu. Playlists stays, reached from the sidebar.
- Row: art, state icon, title over artist, duration, menu button. State icons are the Windows ones, including the playing indicator. Rows look the same on album, artist, genre and playlist pages.
- The state icon is not a button; download, cancel download and remove from this device are in the menu.

Bottom menu:

- Slides up over a dimmed page; closes on a tap outside it and on Android's back. Spacing and links as in the sidebar.
- Song menu (row button or long press) and the player's menu are the same content: play next, add to queue, add to playlist; links under Artists, Album and Genres; edit song details, lyrics editor, update file metadata or download; remove from this device and
  delete song, each with a second tap. In a playlist it also has "Remove from playlist".
- The song menu starts with the song's art, title and artist.
- Choosing a playlist happens in the same menu.
- The sessions panel uses the same bottom menu.
- The navigation sidebar stays as it is. Question dialogs (rename, new playlist, join session) stay dialogs.

## Left to the builder

Component breakdown, sizes, menu height (scrolls when long) and animation.

## Built

- `Components/Menus/` holds `BottomSheet` (replaces the right-hand panel of the player spec), `SongMenu` (rows and player), `SongMenuHeading` and the menu buttons.
- A song menu stays with the song it was opened for, also in the player when the next song starts.
- A row marks the playing song by song, so a song twice in a playlist is marked in both places.
- The art placeholder is the Windows disc icon, about 70% of the tile.
- Changed after seeing it: the state icon is right of the title and artist, with no pause icon; the active song has a highlight-colored title and a bar on its left.
- Open: lyrics already on screen do not refresh when only their text changes.

### Changes after trying it on the phone (2026-12-07)

These replace what is said above where they differ.

- The active song is marked by a highlight title and a line under the title, state, duration and menu, level with the bottom of the album art. There is no bar on the left.
- The row menu button is a larger `more_vert`.
- Pulling down at the top of the Library reads the lists again (`PullToRefresh`, `IMediaHubService.Refresh`). The pull is deliberately long (440px).
- The app also calls `Refresh` when it comes back to the front, so a connection lost in the background is made again.
- The page's bottom gap is inside what scrolls, so a list runs right to the mini player.
- Slide-up menus take at most 65% of the screen, the song at the top stays while the choices scroll, and a drag in a menu is never a pull to refresh.
- Continue is also there on a device that is a remote, while the session's player stands still (both apps). A tap tells that player to play; a player with nothing loaded goes on from its saved queue.
- The Android splash screen is the app icon's cat.
- The library list is virtualized; 2000 songs open in about a quarter of a second.
- The player says what it plays from (library, search, playlist, artist, album, genre) and goes there when tapped. A song added by hand, or a queue that was never started from anything, says "Your queue" (`QueueItem.IsAdded`; the server and every client need
  this version).
- The mini player shows how far the song is, as a line along its top edge. It cannot be dragged.
- Windows: `.lrc` and `.txt` files dropped on the window are added as lyrics (`LyricsImport`, also used by the upload button).
- Windows: the session picker's play button has a play icon.
