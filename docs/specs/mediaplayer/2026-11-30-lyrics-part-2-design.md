# Lyrics part 2 — design

Status: awaiting approval. Scope: the API and the Windows client. Builds on `2026-11-30-lyrics-design.md` (part 1, built): lyrics are per-user records (`EntityLyrics`) coupled to songs by `EntityMediaFile.LyricsID`, stored as raw LRC (or plain) text.

## Intent

Part 1 lets lyrics be uploaded, listed, coupled automatically and followed in the viewer. Part 2 makes them the user's own to shape and to take away: write and time lyrics in an editor, couple them to songs by hand, replace them from a file, export them (and
the songs) in bulk with a file name the user chooses, and click a line in the viewer to jump there.

## Goals

1. **Settings:** a text setting type; two time-step settings; two export-name patterns.
2. **Viewer:** click a timed line to seek; scrolling away pauses following and shows a "back to the current line" button.
3. **Replace on upload:** duplicates are offered for replacing, not only refused.
4. **Link songs:** couple one set of lyrics to any set of songs by hand (and uncouple).
5. **Export:** one file for one item, one zip for several, for lyrics and for songs, named by the user's pattern.
6. **Editor:** a page of line entities with stamping, typed and wheel-adjusted times, paste, reorder, delete, and a sidebar for the file's headers, the coupled songs and a shift of all times.

## Non-goals

- Word-level (enhanced LRC) timing, undo/redo, several people editing the same lyrics at once (last save wins), fetching lyrics from the internet, writing lyrics into audio files, Android.
- East Asian and other legacy encodings (the user dropped it; part 1 reads UTF-8, UTF-16 with a BOM, and Windows-1252).
- An audio player inside the editor: it stamps the position of the song the player bar is playing.
- Batch editing of several sets of lyrics at once.

## Anti-goals

- A Save that loses a header the file had (re, ve and unknown headers are kept).
- An editor or a link change that changes which songs are coupled behind the user's back.
- An export that overwrites one file with another of the same name, or a name that leaves the zip's folder (`..`, absolute paths).
- A zip built in memory: a library of songs must not need its size in RAM.
- Changing how lyrics are found when a song is uploaded (the key is still title, album, first artist).

## Constraints

- Project rules: no commits; one class per file; logical classes rather than helpers; tunable behaviour is a user setting; ask before adding a CSS variable; no size literals in component CSS; text in resx; "song" wording; reuse existing controls.
- Pre-production: no compatibility fallbacks. The one database change (below) is made by regenerating the `Initial` migration again; the user's local database is recreated.
- The server is the authority for lyrics and settings; export needs it, so export is disabled offline, as "save as file" is today.

## Approaches considered

- **Export zip: on the device (chosen) or on the server.** On the device the zip is built from the endpoints that exist (the tagged song download, and a new lyrics source endpoint), shows per-file progress, can be cancelled, and streams to a temporary file. A
  server zip would need new streaming endpoints, cannot be cancelled cleanly, and loses everything on one dropped connection.
- **Editor save: the whole LRC text (chosen) or structured lines.** The editor sends the text with the title, artist and album, and the server parses and stores it, matching how lyrics are stored and read everywhere else. A server-side line model would need a
  new table and API for something the text already expresses.
- **Export naming: a text setting with placeholders (chosen) or presets.** Presets need no new setting type but are not what the user asked for. The text type costs a setting declaration, a table, a getter and a text field, and other settings can use it later.

## Design

### 1. Settings

- `SettingValueTypeEnum.Text`; `SettingDeclarationText(key, default, maxLength)`; table `TableUserSettingText` beside the boolean, integer and enum tables (same shape: the setting row plus the value); the repository, `ResponseSetting`, the API client's update
  call (it already sends a JSON value), `ISettingService` and the settings page handle it. `SettingCatalog.Fingerprint` changes by itself.
- New settings (keys in `SettingKey`, declared in `SettingCatalog`, texts in the resx, shown on the settings page in a "Lyrics" group and an "Export" group):
    - `LyricsStepMilliseconds`: integer, default 1000, range 10 to 10000. The step of the −/+ and of the scroll wheel in the editor.
    - `LyricsFineStepMilliseconds`: integer, default 100, range 10 to 1000. The same with Shift held.
    - `LyricsStampDecimals`: integer, default 2, range 0 to 2. How many decimals of a second a stamped line time keeps: the song position is cut off (not rounded up) to the whole second, tenths or hundredths.
    - `SongExportPattern`: text, default `{title}`, at most 200 characters.
    - `LyricsExportPattern`: text, default `{artist} - {title}`, at most 200 characters.
- A text value is trimmed, must not be empty, and is cut or refused at its maximum like the other settings refuse values out of range.
- The text field saves when it is committed (leaving it or Enter), as the other settings do, and shows a hint listing `{title}`, `{artist}`, `{album}` and that `/` makes folders in a zip.

### 2. Viewer

- **Click to seek:** a timed line (one with a start) is clickable and seeks the player to its time through the existing playback control (the same call the seek bar uses, so a remote device is handled as it is there). A line with no time is not clickable and
  has no pointer cursor. The offset header is already applied to the line times, so a click lands on the time the viewer follows.
- **Scroll-pause:** when the user scrolls the lines by hand, following stops and a button "Back to the current line" shows at the bottom of the view (the queue page's "back to playing" is the model; its script already tells the user's scroll from the one the
  page itself causes). Pressing it, or the lyrics changing (another song), scrolls to the current line and follows again.

### 3. Replace on upload

- `POST /Lyrics` gets an optional query flag `replace=true`. With it, a file whose key matches existing lyrics overwrites that record's text, title, artist, album and timed flag (and `TimeModified`) instead of being refused. Couplings are untouched: songs
  point at the lyrics by ID, so they need no resync. New outcome `Replaced` (in `LyricsUploadOutcomeEnum`); the response carries the lyrics. Without the flag nothing changes: `Duplicate` as in part 1. Two files of one request with the same key: the first
  replaces, the second is a `Duplicate`.
- The organiser, after an upload that has `Duplicate` outcomes, shows a dialog listing them, each ticked "Replace" and with its file name; "Replace" sends only the ticked files again with the flag (the page keeps the bytes it picked), "Skip" closes it. A toast
  says how many were replaced. Files that were created are reported as before.

### 4. Link songs

- `PUT /Lyrics/{id}/Songs` with `{ "mediaFileIDList": [...] }` makes that list exactly the songs coupled to these lyrics: songs in the list get `LyricsID = id` (a song that had other lyrics is moved), songs that were coupled and are not in the list get none.
  Every changed song gets a new `TimeModified`. All IDs must be the user's songs (else 404 `MediaNotFoundException`). A set of lyrics can be coupled by hand to at most `MaxLinkedSongs` songs, a server setting (`ConfigLyrics`, section `Lyrics` of appsettings,
  default 10, at least 1, read as the other limits are, for example `ConfigPlaylist`); a longer list is refused with 400 and a message that names the limit. The limit applies to the list in the request, so lyrics that the upload coupled to more songs than that
  can still be cut down but not left as they are in a request that lists them all. Automatic coupling by key is not limited. The dialog reads the limit from the server (a `GET /Lyrics/Limits` that answers `{ maxLinkedSongs }`) and stops ticking at it, saying
  so. The answer is the lyrics (`ResponseLyrics`, with the new song count). The client then reads the library again (`LyricsService` does, as for upload and delete).
- `LinkSongsDialog` (App/Components/Dialogs): a searchable list of the user's songs (title, artist, album) with checkboxes, the songs already coupled ticked and listed first, and on a song that has other lyrics a note "has lyrics: Title" (from the lyrics
  list). It shows how many are ticked; "Apply" sends the set, "Cancel" closes. A ticked song with other lyrics is moved without a further question. It opens from the organiser's context menu and header (only when exactly one set of lyrics is selected) and from
  the editor's sidebar.
- The list of songs coupled to lyrics is read from the library state (every song has `LyricsID`), so no new read endpoint is needed.

### 5. Export

- **Naming** (`ExportName`, a logical class in Presentation): `Resolve(pattern, title, artist, album) → string path`. `{title}`, `{artist}`, `{album}` (case-insensitive) are replaced; other braces stay as written. Empty values become "Untitled", "Unknown
  artist", "Unknown album" (texts in the resx). The result is split on `/` into folders; each part has the characters a file name cannot hold replaced by `_`, trailing dots and spaces trimmed, `.` and `..` and empty parts replaced by `_`, and is cut to 120
  characters. The extension is added to the last part. An `ExportNameSet` makes the paths of one zip unique, ignoring case, by adding " (2)", " (3)" before the extension.
- **One item:** one song or one set of lyrics is saved as a single file through `IFileSaver`, suggested name the last part of the resolved path. Songs come from the tagged download as now, with the extension of their content type. Lyrics are `.lrc` (timed) or
  `.txt` (plain).
- **Two or more:** one save dialog for a zip (`Songs.zip`, `Lyrics.zip`; the name is a resx text) holding every item at its resolved path. The zip is written with `System.IO.Compression.ZipArchive` to a temporary file as each item is fetched (songs stored
  without compression, lyrics compressed), then the file goes to `IFileSaver` and is deleted whether the save worked, was cancelled, or failed. A progress toast with a cancel button shows "n of m"; cancel stops and deletes the temporary file. An item that
  fails is skipped and counted in the `BulkResult` the page already shows; if nothing could be fetched there is no zip.
- **Lyrics source:** `GET /Lyrics/{id}/Source` answers `ResponseLyricsSource` (`ID`, `Title`, `Artist`, `Album`, `IsTimed`, `Text`, the text as stored). Export builds its file from it: a timed file gets `[ti:]`, `[ar:]` and `[al:]` added when it has none (from
  the record), a plain file is the text as it is. The editor uses the same endpoint.
- **Entry points:** the organiser's context menu and header button ("Export", lyrics), and the song lists' existing "save as file" action, which becomes "Export" with the same menu place and the new behaviour. Disabled offline with the reason the app already
  shows.

### 6. Editor (`/lyrics/{id}/edit`)

- **Layout:** the same page header as the other pages: a back arrow before the title (to the organiser), the lyrics title, and Save and Discard at the end. Below it `OrganiseLayout`: the lines in the main column, the sidebar beside it (below in a narrow
  window).
- **Lines:** each line is a row entity:
    - a drag handle (`SortableList`, as the sidebar's playlists) to reorder;
    - a time input, `mm:ss.xx`, with a − and a + inside it and the scroll wheel, all stepping by `LyricsStepMilliseconds` (Shift: `LyricsFineStepMilliseconds`); wheel up adds, wheel down subtracts; the wheel acts only while the pointer is over a time input and
      then does not scroll the page; a time never goes below 0 or above 99:59.99; an empty time (no stamp) starts from 0 when stepped. Typed input accepts `m:ss`, `mm:ss.x`, `mm:ss.xx`, `mm:ss.xxx` and an invalid entry is marked and not applied;
    - a Stamp button that sets the line's time to the position of the song the player bar is playing, rounded to hundredths; disabled with a reason when nothing is loaded;
    - the line's text, edited by clicking it (Enter commits, Esc cancels);
    - a delete button (no confirmation: Discard undoes everything unsaved).
    - The row is highlighted under the pointer; the **active line** (the one the next stamp goes to) is marked in the theme colour. After a stamp the active line moves to the next one. A hotkey stamps the active line while no text input has the focus; the key
      is chosen against the existing hotkeys (`HotkeyService`) so it clashes with none, and the builder records which.
- **Add and paste:** "Add line" appends an empty line in edit mode. "Paste lines…" opens a text area; each non-blank row becomes a line after the active line (at the end when none); a row that starts with `[mm:ss.xx]` stamps keeps them as times (several stamps
  make several lines, as the parser does).
- **Times shown as written:** the editor shows each line's stamp exactly as in the file, without the offset. The Offset field of the sidebar is the file's `[offset:]` header (milliseconds, positive = earlier, as the viewer applies it); changing it changes no
  line.
- **Sidebar:**
    - *Details:* title (required: Save is disabled while it is empty), artist, album.
    - *File info:* author (`[au:]`), made by (`[by:]`), length (`[length:]`, free text), offset (`[offset:]`, whole milliseconds).
    - *Songs:* the coupled songs (title, artist) from the library state and a "Link songs…" button.
    - *Timing:* "Shift all times by [seconds]" with an Apply button: adds the (signed) value to every line that has a time, clamped at 0; lines without a time are not touched.
    - Headers the sidebar does not show (`[re:]`, `[ve:]`, anything unknown) are kept as they were and written back in their place.
- **Save:** `PUT /Lyrics/{id}` with `{ title, artist, album, text, replaceExisting }` (`RequestUpdateLyrics`; title required and at most 255 characters like upload, artist and album at most 255, text at most 512 KB, `replaceExisting` false when left out). The
  server parses the text, stores it, sets the timed flag, recomputes `MatchKey` from the new title, album and first credited artist, and returns the lyrics (`ResponseLyrics`). Songs already coupled stay coupled; the key only decides what future uploads couple
  to. Discard reloads the saved text.
    - **A key that other lyrics have:** the key is unique per user, so two sets cannot share it. Without `replaceExisting` the answer is 409 (`LyricsKeyInUseException`) and nothing is saved; the editor then asks, in the confirm dialog: "Other lyrics with this
      title, album and artist already exist. Saving replaces them with these lyrics, and their songs are coupled to these." On "Replace" the same request is sent again with `replaceExisting: true`. The server then, in one commit, couples the other lyrics'
      songs to this one (each moved song gets a new `TimeModified`), deletes the other lyrics, and saves this one. This lyrics record, with its ID, is the one that stays. Another user's lyrics are never in reach (the key is per user). The toast says the other
      lyrics were replaced. The limit on songs coupled by hand does not apply to the songs this moves.
- **Leaving with unsaved changes:** navigating away (also the back arrow) asks first, with the confirm dialog, using Blazor's navigation interception. If the hosting does not allow stopping navigation, the builder keeps Discard and a "changes not saved" mark
  in the header instead and records that.
- **The draft:** a logical class `LyricsDraft` (Presentation) holds the headers (ordered, known and unknown) and the lines (a key, an optional time, the text), with the operations the page needs (add, remove, move, set time, step, stamp, paste, shift all, set
  header) and `ToText()`; it knows whether it differs from what was loaded. `LrcDocument` gains what it needs for this: parsing with the offset left out of the times, the headers in order (known and unknown), and writing a document back to text. Parse then
  write then parse gives the same headers and lines.
- **Text written on Save:** headers first (`[ti:]`, `[ar:]`, `[al:]`, then the others in their order, empty ones left out), a blank line is not written, then each line as `[mm:ss.xx]text`, a line with no time as its bare text. A document with no timed line at
  all is written as plain text, with headers only for the fields that have a value. The order of lines is the order on screen; the viewer orders by time when it reads.

## Calls made without being asked

- `Replaced` outcome and `replace=true` as a query flag, not a field.
- The by-hand link limit is on the list in the request, not on automatic coupling; `GET /Lyrics/Limits` tells the dialog the limit.
- Zip entries for songs are stored uncompressed (audio is already compressed); lyrics compressed.
- Export file names: 120 characters per part, `Untitled`/`Unknown artist`/`Unknown album` for empty values.
- Last save wins when two devices edit the same lyrics.
- The editor's hotkey is picked by the builder against `HotkeyService`.
- Leaving with unsaved changes asks, if navigation can be intercepted.
- The settings groups ("Lyrics", "Export") are placed on the settings page where they fit; the user looks at it and says if it should move.
- "Allow saving a key that other lyrics have, after asking" is read as: the edited lyrics replace the other ones and take over their songs. Two sets cannot share a key, so keeping both is not possible; the user can correct this reading.

## Tests

Unit: `ExportName` (placeholders, empty values, folders, invalid characters, `..`, length, extension) and `ExportNameSet` (uniqueness ignoring case); `LyricsDraft` (every operation, dirty tracking, shift clamps at 0 and skips untimed lines, paste with stamps,
round trip with headers kept, offset not applied to times); `LrcDocument` raw mode and writer round trips; the setting declaration for text (trim, empty, maximum); the time input's parse and step (clamps, empty start). Handlers: replace outcomes (replaced,
duplicate without flag, two files one key), link songs (set exactly, move from other lyrics, uncouple, another user's song 404, bumps only changed songs, refused above the limit, the limit from configuration), update lyrics (key recomputed, couplings kept, 409
on a taken key, replace of a taken key moves the other's songs and deletes it in one commit, another user's lyrics 404). Integration: the flows above over HTTP including the text setting; the lyrics source endpoint; export of one and of several items through
the real client against the in-process server (names from the setting, zip entries, a cancelled export leaves no temporary file). The Razor pages are compile-checked and listed for a hand check.
