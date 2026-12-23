# Art blobs keyed by version, and the Android app

Date: 2026-12-17
Status: built (see "Built")
Follows: `2026-12-17-art-blob-urls-design.md` (the Windows app now shows pictures as `blob:` URLs; measured: host about 1.7 GB to about 350 MB, renderer 420 MB to 92 MB).

## Why

1. **The phone has the same problem.** The Android `AlbumArt` and `PlaylistArt` still write a 27 KB `data:` string into every `<img src>` (`SongRow`, `QueueRow`, `SearchRow`, `SessionCard`, the players and so on). Fewer rows are in view than on a PC, but every
   render still carries copies.
2. **`ArtService` keeps every picture it has shown for the whole run, as a base64 string** (`_readyMap`: about 54 KB of UTF-16 per album), and `ArtBlobService` keeps the same string again to compare it. That is nothing for a library of a few albums, and
   hundreds of MB for thousands. The blob service also asks for the whole data string on every call only to find out whether the picture changed, which is the wrong way round: the version of a picture is known cheaply (the album's `TimeArtModified`, the
   playlist's version).

## Goals

- The Android app shows album and playlist pictures through the same `ArtBlobService`, so a render carries a short address, not the picture.
- Neither `ArtService` nor `ArtBlobService` keeps a picture's data string after the blob exists. A picture is read from the device copy (or downloaded) only when a blob has to be made for a version that has none.
- What is shown stays the same: a changed picture shows up, a picture that cannot be had still gives the default tile.

## Non-goals

- A smaller thumbnail size from the server (its own design: the 1000 px thumbnail is also the cover written into local files, so it needs a second size next to it, not a smaller one).
- `MediaSessionBridge` and `FileTagService`: they need the picture as bytes and keep using `GetAlbumArt`.
- Finding the page that still sends a render batch of a few MB (seen as one 16 MiB buffer in the host).
- Revoking the old blob of a picture that was replaced during the run (see Design: the old one stays until the page ends).

## Anti-goals

- A new copy of the picture held in .NET "for later" under another name.
- The Android app and the Windows app drifting apart: one service and one set of tests, with a store for each platform.

## Approaches

- **A. The blob is keyed by (kind, ID, version) (chosen by the user).** The blob service asks `IArtService` only for the version, and for the data only when it has no blob for that version. A changed picture is a new key, so the race the review found (an older
  call replacing a newer one) cannot happen and the ticket logic goes away.
- **B. Keep the strings but evict the least recently used.** Less change, but the blob service still asks for a whole string on every call and compares it. Rejected.

## Design

- **`IArtService` gains `Task<DateTime?> GetAlbumArtVersion(Guid albumID)`**: the album's `TimeArtModified`, or null for an unknown album or one with no picture. It also records the version as known, as `GetAlbumArtUri` does now, so a sync still notices a
  change and raises `Changed`. Playlists need nothing new: their callers already pass the version.
- **`ArtService` stops keeping data strings.** `_readyMap` goes. The picture's bytes come from the device copy (or the download, as now) and the data address is built when asked for. `GetAlbumArt` returns the bytes directly, no longer decoding its own base64.
  The "asked once, shared by many calls", missing-picture and failure rules stay as they are (the 15 or so `ArtServiceTest` tests keep their meaning).
- **`ArtBlobService` keys everything by `(kind, id, version)`.** `GetAlbumUri` asks for the version (null: no picture, returns null); a blob exists for the key: return it; otherwise one shared request reads the data once, makes the blob, and keeps only the key
  and the blob address. `GetPlaylistUri` is the same with the version it was given. The `Made` data string, the ticket and the stale-result branch are removed. Old versions of a picture keep their blob until the page ends (a few KB each; revoking one could
  break an image another view still shows). Dispose revokes all.
- **Android:** a `JsBlobUriStore` for the Android app (the same two script functions in a script next to its own `AlbumArt`, path from `GetComponentPath`), scoped registrations of `IBlobUriStore` and `IArtBlobService` in the Android `MauiProgram`, and
  `Home/AlbumArt.razor` and `Home/PlaylistArt.razor` call `IArtBlobService` as the Windows ones do. `PreviewUri` stays a data address.

## Constraints

- No Blazor or MAUI type in `Presentation`. Repository conventions apply (one class per file, no `!`, never commit, `git add` new files).
- The Android WebView supports `fetch` of a `data:` address and `URL.createObjectURL`; the app cannot be driven from the command line, so the Android check is by hand on the phone.

## How it is checked

- Unit tests: `ArtBlobServiceTest` changes with the design (one blob per version, none made for a version that has one, no data requested when a blob exists, a changed version makes a new blob and keeps the old, a missing picture gives null, a failure is tried
  again, two playlist versions keep both); `ArtServiceTest` gets tests for `GetAlbumArtVersion` (null for unknown or no art, the version otherwise, recorded as known) and for the bytes coming back without a base64 round trip. Existing `ArtServiceTest` and
  integration tests pass unchanged.
- By hand on the Windows app: the same Organise and Library trip as before (host about 350 MB, renderer 92 MB is the figure to keep). By hand on the phone: lists, queue, search and the player show their pictures, a replaced picture shows up, and the memory of
  the app does not climb while scrolling the library (Android Studio profiler or `adb shell dumpsys meminfo com.noxy.net.mediaplayer`).

## Left to the builder

- Whether `GetAlbumArtVersion` shares the metadata-list scan with `GetAlbumArtUri` (one lookup of the album for both).
- How the Android `JsBlobUriStore` and the Windows one avoid copying their small bodies (a shared class with the script path passed in, or two small classes).
- The Android app is installed with the command in the notes (`-t:Install`, Release, JDK 21); it is the user's phone, so the build is made and the install is asked for.

## Built

Done 2026-12-17, as designed. Checked 2026-12-23: the art unit tests (98) and integration tests (45) pass and the Android app builds with no warnings.

- The Android app has its own `JsBlobUriStore` and `Components/Home/AlbumArt.razor.js`.
- The hand checks on Windows and the phone are probably done, as the user recalls; no figures were recorded.
- **Known and left:** `GetAlbumUri` and `GetAlbumArtUri` each read the version, so a sync landing between them stores the new picture under the old version (corrects itself at the next call). A failure of the metadata store in `GetAlbumArtVersion` still
  reaches
  `AlbumArt`. The Android `JsBlobUriStore` can import its script twice on a burst of first calls. A lasting disk or network failure is not remembered, so each render tries again.
