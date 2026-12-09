# Playlist picture and sidebar mark

## Intent

The user wants to see in the Windows sidebar which playlists are on the computer or playing, and to give a playlist a picture of their own.

## Approaches

- **Own picture (chosen).** Uploaded, stored and resized by the server like an album picture, cached on each device.
- **A set of icons.** Smaller, but not their own image.
- **A collage of album covers.** No work for the user, not their own image.

## Sidebar mark (Windows)

At the end of a playlist's row, the first that applies:

1. The queue plays this playlist and it is playing: speaker.
2. A song of it is downloading: progress.
3. It has songs and every one is on this computer: tick.
4. Otherwise nothing, also when the device does not know the playlist's songs.

Playlist "Refresh" is removed from the Windows menu: changes are pushed, and opening a playlist fetches it.

## Playlist picture

- Server: `Playlist.TimeArtModified`; `GET`, `PUT` and `DELETE Playlist/{id}/Art`, handled as album art is (same thumbnail size, 10 MB limit). A change moves `TimeModified` and is pushed. Deleting the playlist deletes the picture.
- Devices cache it by the art time and show it offline.
- It replaces the coloured tile everywhere. "Remove picture" brings the colour back.
- Chosen in the New and Edit forms of both apps. The phone's "Rename" becomes "Edit" (name, duplicates, colour, picture).

## Non-goals

Writing the playlist picture into files; choosing icons; collages.

## Built (2026-12-08)

As above. Pictures of albums and playlists share one store (`IArtStorageService.SaveArt/OpenArt/DeleteArt`, by ID) on the server and one cache on the devices. A deleted playlist's cached copy stays on a device until its local data is wiped. The column is part
of the `Initial` migration. The look of both apps is unchecked.

Added after feedback: the picture is chosen by pressing the preview tile (pencil), with a small × to remove it. The phone's playlist rows and Home tiles show the same mark, and open a menu (Play, Download all, Edit, Delete) by long press; rows also have a ⋮
button.
