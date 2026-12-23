# A small size of album and playlist art

Date: 2026-12-17
Status: built (see "Built")
Follows: `2026-12-17-art-blob-urls-design.md` and `2026-12-17-art-blob-by-version-and-android-design.md` (every picture is now one `blob:` URL per version; the remaining weight is the picture itself).

## Why

The server keeps one picture for each album or playlist: the thumbnail made when it was stored, at most 1000 px (`Art:ThumbnailMaxPixels`). Lists and tables show it at 36 to 92 CSS px (`--size-art-sm` to `--size-art-xxl`, tables 40 px; a phone at about 3 times
density needs about 150 px for a 48 px thumbnail). The WebView decodes each distinct picture at its full size (about 4 MB at 1000 px, about 0.15 MB at 192 px), and the device copy and the download carry the full picture too. A small size for the places that
show art small cuts all three.

## Goals

- The server can give a **small** picture (192 px longest side) as well as the **full** one, for albums and for playlists.
- Lists, tables, rows and the mini player ask for the small one; screens that show the picture large keep the full one.
- Nothing is backfilled: a small picture is made the first time it is asked for and kept.

## Non-goals

- The full picture is unchanged (1000 px). It is also the cover written into local files (compared byte for byte), the media notification's picture and the picture of the full player and the song page; none of that changes.
- No second stored upload: the server never keeps the original, only the 1000 px thumbnail, so the small one is made from that.
- Making the small size a user setting: it is a server setting (`Art:SmallThumbnailMaxPixels`), not a per-user one.
- Old and new mixed versions are not handled by extra code: an old server ignores `size` and sends the full picture (the new client then holds a full picture under the small name, which is only larger than needed); an old client never asks for small.

## Anti-goals

- A picture the user replaced showing its old small version: the small one is dropped when the full one is replaced or deleted.
- Embedded covers in local files changing or every file flagged out of date: they keep reading the full picture.

## Approaches

- **A. The server makes the small one on demand and keeps it beside the full one (chosen by the user).** First `Art?size=Small` resizes the stored thumbnail and saves it; later requests read the file. No backfill, no migration. Needs a server deploy.
- B. Make it when a picture is stored and backfill the existing ones: touches every stored picture, which the pre-production rule rules out. Rejected.
- C. Shrink on the device: still downloads 1000 px, adds an image library to both apps, no server deploy. Rejected.

## Design

**Shared**

- `ArtResolutionEnum { Full, Small }` in `Domain/Enums` (used by the API, `Presentation` and the apps).
- `ConfigArt.SmallThumbnailMaxPixels` (`[Range(32, 2048)]`, default 192), set in the `Art` section of the API's `appsettings.json` next to `ThumbnailMaxPixels` (`"SmallThumbnailMaxPixels": 192`), validated at start like it, and covered in `ConfigArtTest`
  (default, range). A new value applies to small pictures made after the change; the ones already kept are not made again.

**Server**

- `GET Album/{id}/Art` and `GET Playlist/{id}/Art` take an optional query `resolution` (`Full` is the default), passed in `QueryAlbumArt` and `QueryPlaylistArt`.
- `IThumbnailService.CreateThumbnail(byte[] image, int maxPixels)` (the existing one passes the configured full size); a JPEG that already fits is returned as it is, as now.
- `IArtStorageService` gets `OpenSmallArt` and `SaveSmallArt`; the small picture is a second file next to the full one, and `SaveArt` and `DeleteArt` remove it too.
- The handlers (`HandlerAlbumArt`, `HandlerPlaylistArt`): for `Small`, open the small file; if there is none, read the full one, make the small one with the thumbnail service, save it, and return it. The ETag names the resolution as well as the art time, so a
  304 for one size is never taken for the other.

**Client**

- `IApiClient.GetAlbumArt(Guid, ArtResolutionEnum)` and `GetPlaylistArt(Guid, ArtResolutionEnum)` send `?resolution=Small` for the small one.
- `IArtCacheStore` keeps a copy for each resolution (`Get`, `Save` with the resolution; `Delete(albumID)` and `Clear` remove every resolution). Saving a new version replaces only the same resolution's older copy.
- `IArtService`: `GetAlbumArtUri(Guid, ArtResolutionEnum)` and `GetPlaylistArtUri(Guid, DateTime, ArtResolutionEnum)` take it; `GetAlbumArt(Guid)` (bytes) stays full only. The missing-picture rule holds for both resolutions (no picture is no picture).
- `IArtBlobService.GetAlbumUri(Guid, ArtResolutionEnum)` and `GetPlaylistUri(Guid, DateTime, ArtResolutionEnum)`; the blob key gets the resolution.
- `AlbumArt` and `PlaylistArt` (Windows and Android) get a parameter `Resolution` (`ArtResolutionEnum?`, with `ResolutionCurrent` defaulting to `Small`). The places that show a picture larger than 96 CSS px (the song page cover, the Android full player, the
  playlist and metadata editors where larger) pass `Full`.

## Constraints

- Repository conventions apply: one class per file, no `!`, enums end in `Enum`, never commit (`git add` new files), no inline logic in markup, parameter defaults as the project's rules say.
- The server must be deployed for the small size to arrive (`Noxy.NET.MediaPlayer/deploy/deploy.ps1`; the user runs it, or says to).

## How it is checked

- Server unit and integration tests: small is made on the first request and read from the file on the second; the small file is gone after the picture is replaced or deleted; the ETag differs per resolution and a 304 works for each; an unknown resolution is a
  400; a picture already at most 192 px comes back unchanged.
- Client unit tests: the API client sends the resolution; the cache keeps both resolutions of one album and `Delete` removes both; `ArtService` caches and shares per resolution and `GetAlbumArt` stays full; `ArtBlobService` keeps a blob per resolution.
- By hand after the server is deployed: on Windows, the renderer's memory on the Organise and Library trip (the figure to beat: 92 MB), and the song page and full player still sharp; on the phone, lists and queue show pictures, the full player is sharp, and
  `adb shell dumpsys meminfo` while scrolling the library.

## Left to the builder

- The file name of the small picture, and the cache-store file naming for the resolutions.
- How the ETag names the resolution, and the exact status for an unknown resolution.
- Which call sites show a picture larger than 96 CSS px (read their `--size-*`); the list above is the expected set.

## Built

Done 2026-12-17, as designed; the query is `?resolution=Small`. Checked 2026-12-23: the art unit tests (98) and integration tests (45) pass and the Android app builds with no warnings.

- `ISmallArtService` / `SmallArtService` make the small picture; the device copy of it is `<id>.<ticks>.small.jpg`.
- `Full` is passed by `SongHeader`, `PlaylistCard`, `PlaylistTile`, the Android `FullPlayer` and `SongEditor`; everything else asks for `Small`.
- The deploy and the hand checks are probably done, as the user recalls; no memory figures were recorded.
- **Known and left:** a cancelled caller removes the in-flight entry, so a second resize can start (wasted work only). No test covers a failing save, a throwing resize, a cancelled caller or a numeric `resolution` value. A stale small picture can stay until
  the
  next replace if a replace lands during the first small request. The Android app defines no `--size-art-*` variables, so the squares that use them there have no set size.
