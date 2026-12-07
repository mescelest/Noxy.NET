# Phone full player

## Intent and design (as the user described it)

- A top bar: the collapse arrow on the left; on the right a menu button that slides a menu in from the right.
- A square album art, then the song name with the artist under it, and a lyrics button to their right.
- The seek bar with elapsed time, remaining time (in the middle) and length.
- Shuffle, previous, play/pause, next, repeat. Play is a large highlight circle; the other four are plain icons of one size.
- At the bottom, alone for now, a button saying Solo, Player or Remote, as on Windows. It slides in a panel from the right with the current session (its song, its devices, leave) and the other sessions (join).
- The menu: play next, add to queue, add to playlist; links under Artists, Album and Genres; Edit song details, lyrics editor, update file metadata (or download when the song is not on the phone); at the bottom, remove from this device and delete song, each
  with a second tap.
- With nothing to play, play next and add to queue make the chosen songs the queue, paused (all clients; a remote only puts them in).

## Output and sessions

- Where this device's sound goes and which device of the account plays are separate controls.
- Phone: bottom of the player, output on the left (what is in use; it opens Android's own switcher), sessions on the right. While the phone is a remote the output button is disabled and names the device that plays.
- Windows: an "Audio output" choice in the device section of Settings, kept on that PC, with "System default" first.

## Later

The lyrics editor link should go to the song's lyrics when it has some, and otherwise to a new-lyrics editor. For now it opens the blank page.
