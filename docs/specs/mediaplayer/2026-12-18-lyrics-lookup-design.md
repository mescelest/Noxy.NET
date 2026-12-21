# Lyrics lookup — design

Status: awaiting approval. Scope: the API and the Windows client.

## Intent

A song with no lyrics should be one click from lyrics. Listening to a song, opening the lyrics panel and finding it empty, the user wants to press a button, pick a match from an online source and have the lyrics there, then go to the editor if they are not
good
enough. The same lookup is useful from the lyrics list (add lyrics without a file) and from the editor (import into the draft).

## Goals

- One shared dialog, "Find lyrics online", that searches LRCLIB (lrclib.net) and lets the user pick a result.
- Three entry points: the lyrics viewer's empty state, the lyrics list, the lyrics editor.
- Timed (synced) lyrics when the source has them, plain otherwise, stored exactly like uploaded lyrics (`EntityLyrics`, LRC text).

## Non-goals

- No bulk or automatic fetching of lyrics for songs that have none (it would hit a free community service thousands of times).
- No Android work for now. The phone already has lyrics pages, but this change is Windows only. The server endpoints and `ILyricsService` calls are client-neutral, so a phone sheet can follow.
- No other sources (Genius and similar need keys, give no timed text and forbid scraping).
- No new user setting, no change to the LRC format, the coupling or the saved data.
- No sending user data to the source beyond the search terms.

## Anti-goals

- Lyrics saved without the user having chosen a result.
- Existing lyrics replaced silently.
- The app failing or hanging because the source is down or slow.

## Constraints

- Follow `docs/UI-GUIDE.md`, the existing controls and dialogs, fixed row heights; no new CSS variables without asking; user text in `AppTexts`; mediaplayer UI says "song".
- One class per file, logical classes rather than helpers, no compatibility fallbacks (pre-production).
- The source is an external service: the server makes the call, with a descriptive `User-Agent`, a timeout, and no user identifiers in the request.

## Approaches considered

- **A. A dialog opened from the viewer, the list and the editor, with the server proxying LRCLIB (chosen).** One dialog and one endpoint serve all entry points. The user always sees what they pick.
- B. One-click "Get lyrics" taking the best match without a dialog. Fastest, but a wrong match is saved silently, which is an anti-goal.
- C. Bulk fill for all songs without lyrics. Rejected as a non-goal.
- Calling LRCLIB straight from the client was also considered; the server is better because there is one HTTP client, one User-Agent and one failure path, and the phone can reuse it.

## Design

### Server

`GET lyrics/lookup?title&artist&album` (per user, like the rest of the API; at least a title or an artist is required, else 400) calls LRCLIB `GET /api/search` and returns a list of candidates:

`ResponseLyricsLookup`: `Title`, `Artist`, `Album`, `DurationSeconds`, `IsTimed`, `Text`. `Text` is the synced LRC when the candidate has it, else the plain text. A candidate with neither (instrumental) is left out. At most 20 candidates, synced ones first.

The call goes through a small source class behind an interface (one class per file), so tests can fake it. Source failure (timeout, non-success, bad body) is not a server error: the endpoint answers with a result the dialog can show as "The lyrics service
could not be reached"; an empty search is an
empty list, which the dialog shows as "No lyrics found".

### Saving a result (viewer and list)

`PUT`/`POST` through the existing lyrics commands, with no new storage:

- **From the viewer:** a new command creates the lyrics from the chosen text, titled with the playing song's own title, artist and album (not the source's), so the `LyricsKey` matches the library, and couples them to that song. The viewer then shows them.
- **From the list:** the user's own typed title, artist and album (the dialog fields at the time of the search) name the lyrics; auto-coupling by key does the rest, as with an upload.
- **Same key already exists:** the dialog asks whether to replace them, as upload does with `replace=true`. Nothing is replaced without that answer.

The builder decides whether this is one new command (create or replace, with an optional song to couple) or reuses `CommandLyricsUpload` with the text as a file; the former is likely cleaner since no file name is involved.

### Dialog (`LyricsLookupDialog`)

Title, Artist and Album fields (editable) and a Search button. Results as a list with title, artist, duration and a "synced" or "plain" badge; one is selected, and its text shows as a preview below. "Use these" and Cancel. It searches on open when pre-filled.
States: searching,
no results, service unreachable. Built from the existing dialog and list components.

### Entry points

- **Lyrics viewer (`LyricsCurrent`):** the empty state for a song with no lyrics gets a "Find lyrics online" button. The dialog is pre-filled from the song. After "Use these" the viewer reloads.
- **Lyrics list (`LyricsOrganise`):** a "Find online" button beside Upload; the dialog opens empty.
- **Lyrics editor (`LyricsEdit`):** an "Import" button; the dialog is pre-filled from the draft's fields (and the linked song's tags when the draft has none). "Use these" fills the draft's text and, where the draft has no title, artist or album, those too.
  Nothing is saved until
  Save. When the draft already has lines it asks first, like `LyricsReplaceDialog`.

## Calls made without being asked

- LRCLIB as the only source, called from the server.
- Synced text preferred over plain when a candidate has both.
- Fields editable because the source matches terms closely ("(Remastered)" and typos give no result).
- Viewer saves under the song's tags, not the source's, so the key matches the library.
- 20 candidates at most, instrumentals left out.
- Windows only for now.

## Left to the builder

- The exact LRCLIB request shape (`/api/search` with `track_name`, `artist_name`, `album_name`, or `q`), the timeout, and the `User-Agent` text.
- Whether the viewer's save and the list's save are one command or two.
- Where the dialog's search state lives (a value object with behaviour, per project preference).
- Tests: the lookup mapping with a faked source (synced preferred, instrumental dropped, failure and empty results), the create/replace command (key from the song's tags, couples the song, replace only when asked), and the draft import (fills empty header
  fields only).

## Built

Windows and the server, as designed. Differences and additions:

- **Server:** `ILyricsSourceService` with `LrclibLyricsSourceService` (config section `LyricsSource`: `BaseUrl`, optional `Contact` added to the `User-Agent`, `MaxCount` 20, `TimeoutSeconds` 10). Searches go one at a time through a gate, because LRCLIB is
  reported to refuse parallel requests. Names are cut to 255 characters, and a match whose text is over `LyricsLimit.MaxTextLength` is left out. `GET Lyrics/Lookup?title&artist&album` answers 400 without a title or an artist and 503 when the source cannot be
  reached. `POST Lyrics/Create` (`RequestCreateLyrics`: title, artist, album, text, optional `MediaFileID`, `Replace`) stores a match like an upload does: it couples waiting songs by key, couples the given song by ID (`ILyricsRepository.CoupleSong`), answers
  409 on a key that exists unless `Replace`, and keeps the ID and songs of replaced lyrics.
- **Client:** `LyricsLookupTerms` (value object), `ILyricsService.LookUp` / `Create`, `LyricsDraft.ImportLookup` (replaces the lines and the offset, fills only blank title, artist and album). `LyricsLookupDialog` is shared by the three entry points: the
  viewer's empty state (saves under the song's own tags and couples it), the list's "Find online" button (names the lyrics from the typed terms, a blank one filled from the match), and the editor's "Import" (asks before replacing lines, saves nothing).
- **Not done:** no per-user rate limit on the lookup endpoint (the gate only serialises it), no admin switch, no Android sheet (the phone has lyrics pages; a sheet like `GenreSuggestionSheet` can use the same endpoints).
