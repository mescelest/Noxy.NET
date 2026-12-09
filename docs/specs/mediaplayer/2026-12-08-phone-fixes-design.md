# Phone fixes and polish

## Intent

Problems the user found while using the phone app. Editing on the phone (the song page; albums, artists and genres) is a separate design, done after this.

## Goals and non-goals

- Goals: the list below.
- Non-goals: any editing screen; changes to the Windows app beyond what a shared service needs.

## Approaches

One sensible way: fix each in place with the controls the app already has (bottom sheet, long press as on song rows, header buttons, confirm buttons). New controls would only add a second way of doing the same thing.

## Design

Home and player:

- Playlists are large squares of art with the name in small text underneath. A line over the art gives the number of songs and the duration.
- A long press on the album art in the player opens the player's menu.
- Lyrics have more space between lines, growing with the text size.

Search and loading:

- The search icon closes the keyboard when the field is open.
- The loader is centered on the page, on every page that has one.
- The Server tab shows nothing but the loader until all of it is loaded.

Invitations:

- Email and "expires after" are on one line.
- Each invitation has a menu button, and a long press opens the same menu: Copy code (when there is a code) and Revoke (second tap). An invitation that is no longer waiting has no menu.

Administration:

- Proper tabs. The title is "Administration - Users", "- Roles" or "- Server".
- Rows are told apart by an icon and a divider.
- New role is a ghost plus button in the header, on the Roles tab.
- Each role has a menu button and long press: Edit and Delete (second tap).
- Each user has the same menu for remove, restore and delete (builder's proposal, for one kind of row everywhere). The role dropdown stays on the row.
- Your own row says "You" where the dropdown would be. An administrator's says "Administrator".

Settings and safety:

- A setting's help opens in the bottom sheet.
- Every destructive button asks for a second tap, "remove selected" included. Sign out does already; check it on the phone.

Behaviour:

- A changed device name reaches the other devices at once.
- Unplugging or disconnecting the audio output pauses.
- The media notification shows the position and duration, and dragging it seeks.

## Left to the builder

Sizes, icons, how long the confirm state lasts on "remove selected", and component breakdown.

## Built

- `ResponsePlaylist.Duration` comes from the server; a playlist already cached on a device shows 0:00 until the list is read again (any playlist played or changed).
- A device name goes out through the hub's `RenameDevice`; a failure is only logged, the next registration sends the name.
- `IAudioPlayer.OutputLost` pauses, also a song that was still downloading.
- The media notification can be dragged to seek.
- `Menus/AdminRow` is the row of invitations, roles and users. Restore asks for a second tap, as the removals do.
- To check on the phone: Home squares; the keyboard's search key; centered loaders; invite form on one line; long press on rows and on the player art; tabs, title and new role button; changing an ordinary user's role (not reproduced here); setting help; lyrics
  spacing; sign out asking twice; unplugging; notification time and drag; a rename seen on Windows.
