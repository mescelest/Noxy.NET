# Lyrics — design (part 1)

Status: awaiting approval. Scope: the API and the Windows client.

This is built as two parts so the user can get a feel for the basics before the rest is designed in depth. Part 1 (this document's scope) is the lyrics records, automatic coupling, lyrics upload, the organiser list, the viewer and the player-bar button, plus
an empty editor page. Part 2 is brainstormed after part 1 has been used; what it holds is listed under "Part 2" below. The data model is the same for both, so nothing in part 1 blocks part 2.

## Intent

Songs should have lyrics, shown beside the music and, when they are timed, following it line by line. Lyrics a user has made or collected must not be tied to the life of an audio file: deleting a song by mistake must not lose them, and the whole collection
must be exportable, so a library can be moved elsewhere with its lyrics.

For that reason lyrics are their own records in the database. A song is coupled to them, by a match on its tags or by hand, and the coupling can be made again. They are not written into the audio files.

## Goals

- A lyrics record per set of lyrics, per user, that outlives the songs coupled to it.
- Plain lyrics and timed lyrics (LRC), both kept as the text the user brought.
- Coupling: automatic on song upload and on lyrics upload, by the key title + album + first artist. The model allows one set of lyrics for many songs.
- Three pages: the lyrics organiser (list), the lyrics viewer (follows the playing song), the lyrics editor (stub).
- A player-bar button for the viewer that works like the queue button.

## Part 2 (not in this document's scope)

- The "Link songs…" dialog: manual coupling of one lyrics to one or more songs, moving a song between lyrics, unlinking.
- Export: one lyrics as `.lrc`/`.txt`, and a zip of the selection, built like the song download.
- Replacing existing lyrics on upload (part 1 refuses a duplicate key with a message).
- In the viewer: click a line to seek, and pausing follow when the user scrolls.
- The editor and timer.

## Non-goals

- The editor and timer. Its page exists and is empty.
- Writing lyrics into audio files (no tag writing, no "update file metadata" involvement).
- Backfill: songs already in the library get lyrics only when re-uploaded or when lyrics are uploaded that match them (pre-production, no backfill).
- Uploading a `.lrc` together with a song. The song uploader keeps accepting audio only.
- Word-level (enhanced LRC) timing. Word stamps are dropped; the line stays.
- Syncing lyrics to other devices in real time. A page reads them when it opens.
- Android (no player exists).

## Anti-goals

- A song upload that fails or slows noticeably because of lyrics.
- Lyrics a user edited or uploaded being replaced silently by an upload.
- Deleting a song, or all songs, deleting lyrics.

## Constraints

- Project rules: one class per file, logical classes (value objects with behaviour) rather than helpers, no compatibility fallbacks, ask before adding a CSS variable, no size literals in component CSS (`StyleRuleTest`), reuse existing controls, user text in
  the resx files, mediaplayer UI says "song".
- Tunable behaviour becomes a user setting. None is expected here; see the calls below.

## Approaches considered

1. **LRC text in the audio file's lyrics tag, database as cache.** Portable on its own, but players without LRC support show raw stamps, a retag or tag write touches the file, and deleting the only copy loses the lyrics anyway. Rejected by the user in favour
   of 3.
2. **SYLT frame for MP3, LRC-in-tag for the rest.** Cleaner in some players, but two write paths and two readers for little gain. Rejected.
3. **Own records, coupled by a key and by hand, exported as `.lrc` (chosen).** Lyrics survive deleting the song, reattach on re-upload, and leave the audio files alone. The cost is that a retag changes the key and silently uncouples a song, which the manual
   link covers.

## Design

### Data

- New `EntityLyrics` (per user): `Title`, `Artist` (nullable), `Album` (nullable), `MatchKey`, `Text` (the raw text as uploaded or read), `IsTimed`, `TimeModified`. The key is built by a logical class `LyricsKey` from title, album and first artist: trimmed,
  case-folded, runs of whitespace collapsed, parts joined with a separator that cannot occur in them. An empty album or artist is a part of its own, so "no album" is a key too.
- `EntityMediaFile` gets a nullable `LyricsID` (foreign key, set null when the lyrics are deleted). A song has at most one set of lyrics; a set has many songs. A song deleted leaves the lyrics alone.
- `ResponseMediaFile` gets the nullable `LyricsID`, so a client knows whether the playing song has lyrics.
- Migration: all the schema changes lyrics need are made in part 1. The existing `Initial` migration is deleted and a new one generated (pre-production, no migration history to keep).

### LRC

A logical class `LrcDocument` parses the text: header lines `[ti:]`, `[ar:]`, `[al:]`, `[offset:]` (milliseconds, applied to every stamp), lines with one or more `[mm:ss.xx]` stamps (a line with several stamps becomes several lines), word stamps `<mm:ss.xx>`
dropped, lines sorted by time, lines with no stamp in a file that has some are kept as untimed text at the position they appear. Text with no stamps at all is plain lyrics: every line untimed, `IsTimed` false. Parsing never throws: any text is accepted.
`LrcDocument` also produces the lines the viewer needs and the text for export.

### Coupling

On **song upload** (`UploadProcessor`, after the metadata is resolved, inside the same commit as the song):

1. Build the key from the song's chosen title, album name and first artist. If the user has lyrics with that key, set the song's `LyricsID` and stop. Existing lyrics always win.
2. Otherwise, if the file's tag holds lyrics (read by `MediaTagReadingService` into a new `Lyrics` field of `MediaTagSet`), create a record from them (title, artist and album from the song) and couple it. Tag lyrics that are LRC text are timed lyrics.
3. Otherwise the song has none.
   Reading lyrics is best effort, like the loudness: a failure gives no lyrics and never fails the upload.

On **lyrics upload** (organiser, `.lrc` and `.txt`): the title comes from `[ti:]`, else from the file name read as `Artist - Title` (artist from `[ar:]` first), else the file name without its extension, else "Untitled lyrics". An upload is never rejected for a
missing title. If the user already has lyrics with the same key, that file is refused with a message saying so and the existing lyrics are untouched (replacing is part 2). A created record is coupled to every song of the user with the same key whose `LyricsID`
is null. A song that already has lyrics, however it got them, keeps them.

**Manual link** is part 2. Until then an upload that finds no song stays in the list with no songs, and couples itself when a matching song is uploaded.

**Deleting lyrics** uncouples every song and removes the record. Nothing else is deleted.

### API

- `GET lyrics`: the list without text: ID, title, artist, album, `IsTimed`, number of songs.
- `GET lyrics/{id}`: the lines (time, text) for the viewer.
- `POST lyrics`: upload (multipart, one or several files, field `files`, at most 50 files of at most 512 KB); the result says per file whether it was created, refused as a duplicate, or empty. A file is read as UTF-8 (a byte order mark picks UTF-8 or UTF-16),
  and when its bytes are not valid UTF-8 as Windows-1252, so old Western files keep their accented letters. Other legacy encodings cannot be told apart and come out garbled.
- `POST lyrics/Delete` with the IDs in the body: deletes a set of lyrics (the selection of the organiser) and answers 204. It is a `POST` with a body, as the other bulk removals of the app are, because a `DELETE` with a body is dropped by some clients and
  proxies. There is no `DELETE lyrics/{id}`: one set of lyrics is a set of one.

All are per user, like the rest of the API, and follow the existing CQRS shape.

### Pages (App)

- **Lyrics organiser** (`/lyrics`): the list, built like the other list pages with the same selection and context menu. Columns: title, artist, album, timed or plain, number of songs. Actions: upload, delete, edit (opens the stub). Reached from the navigation
  next to the other library pages.
- **Lyrics viewer** (`/lyrics/current`): shows the playing song's lyrics. Timed lyrics highlight the current line (the last line whose time has passed) and scroll it into view; plain lyrics scroll freely. A song with no lyrics shows an empty state that links
  to the organiser; so does an empty queue. The header carries a link to the organiser.
- **Lyrics editor** (`/lyrics/{id}/edit`): a routed page with the title of the lyrics and an empty body.
- **Player-bar button**: next to the queue button, same pressed state and return URL logic as `ClickQueueHandler`, opening `/lyrics/current`.

### Export (part 2, recorded so the data supports it)

One lyrics exports as `.lrc` (timed, with title, artist and album headers) or `.txt` (plain), named `Artist - Title`; a selection exports as a zip, built like the song download. Nothing in part 1 prevents this: the raw text is stored as uploaded.

### Tests

Unit: `LrcDocument` (headers, offset, multiple stamps, word stamps, plain text, rubbish), `LyricsKey` (case, whitespace, empty album and artist). Integration: song upload couples by key and creates from tag lyrics, song upload never overwrites, lyrics upload
couples waiting songs, a duplicate key is refused, deleting a song keeps the lyrics, deleting lyrics uncouples the songs.

## Calls made without being asked

- Routes `/lyrics`, `/lyrics/current`, `/lyrics/{id}/edit` and the player-bar button opening the viewer.
- A duplicate key on lyrics upload is refused in part 1.
- `.txt` is accepted for plain lyrics next to `.lrc`.
- Sidecar `.lrc` and tag lyrics: tag lyrics only on song upload; the sidecar route is replaced by the lyrics upload.
- No user setting; the viewer's behaviour is fixed for now.
