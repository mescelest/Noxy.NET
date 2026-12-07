# Phone playlist page

## Built (2026-12-07)

- The header is headed by the playlist's name and has the select mode button and a menu (Rename, Delete; delete asks first).
- Under it: the playlist's tile, the number of songs with the total length below, and a play button. No shuffle here; it is in the player.
- Songs are the library's rows. The select mode works as the queue's: drag handle, checkbox, and a red trash can in the header (in place of the menu) (`ReorderList` is shared by both).

## Changes show at once

- Playlist remove, reorder, rename, edit, delete and the order of playlists change on screen before the server answers, and are undone if it refuses (`PlaylistService`). Adding a song to a playlist still waits.
- A remote's queue edits show at once (`IQueueService.ApplyAhead`); offline nothing is shown ahead.
