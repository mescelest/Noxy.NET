# Album art as blob URLs (Windows app)

Date: 2026-12-17
Status: design, waiting for approval

## Why

In the Windows app the memory climbs to about 1 GB while the user goes back and forth between pages such as Organise and Library; the app starts at about 180 MB. A heap dump of the running app (2026-12-17) showed why:

- The two largest objects in the .NET heap (a 128 MiB `char[]` and a 64 MiB `byte[]`) are Blazor WebView messages: `["RenderBatch",2459,"<base64>"]`. Single messages of 8 to 16 MB were found, and the buffers stay allocated after use.
- The text left in those buffers is image data. `ArtService` gives every picture as a `data:image/jpeg;base64,…` string (about 27 KB for a 20 KB JPEG), and `AlbumArt` writes it into `<img src>`. Every row of `MediaFileTable` has its own `AlbumArt` (the Title
  cell), and the table draws the visible rows plus 20 above and below, so a fresh render sends one copy of the string per row. The WebView then holds the same copies in the DOM (the renderer process was 420 MB).
- The library is small (a few hundred files and 3 cached pictures, 59 KB), so the size is the repetition, not the pictures.

The cover-art design (2026-11-24) chose "a small `data:` URI" without a table of this many rows in view.

## Goals

- A render carries a short address for a picture, never the picture. Going back and forth between Organise and Library no longer grows the host process or the WebView renderer.
- A picture goes from .NET to the WebView once for each version of it, not once for each row and each render.
- What is shown stays the same: a changed picture shows up (the art time of the album or playlist), a picture that cannot be had still gives the default tile.

## Non-goals

- The Android app. It has the same `AlbumArt`, but a phone shows few rows at a time. `IArtService` and its `data:` addresses stay as they are, so Android is not touched.
- The trim of the heap while the window is hidden, and the timers that stop while it is hidden (done earlier the same day, separate).
- Smaller thumbnails (`ThumbnailMaxPixels` is 1000). A table shows them at a few dozen pixels, but a smaller size is a different change.
- `PreviewUri` (a picture the user chose and has not saved) stays a `data:` address: there is one of it at a time.

## Anti-goal

A solution that keeps the picture in the WebView once per row in another form (for example a per-row blob) would not fix this.

## Approaches

- **A. `blob:` URLs, made once for each picture (chosen).** A small scoped service in the Windows app gives each picture to a JS module once; the module makes one blob URL and the service returns it. Needs only what the app already does (JS modules, a scoped
  service as `ThemeService` is) and does not depend on how the art cache stores its files.
- **B. A virtual host for the art cache folder (`https://art.noxy/<file>.jpg`).** Nothing crosses the interop and Chromium caches the files, but it needs the WebView2 API (Windows-only plumbing), the cache's file names would have to be known to the page, and a
  file deleted while shown is a broken image.
- Rejected: smaller thumbnails or fewer overscan rows. Both only shrink the repetition.

Chosen by the user on 2026-12-17: A.

## Design

- **`ArtBlobService`** (Windows app, `Services`, registered scoped like `IThemeService`, because `IJSRuntime` belongs to the WebView):
    - `GetAlbumUri(Guid albumID)` and `GetPlaylistUri(Guid playlistID, DateTime version)`, both `Task<string?>`: a `blob:` address, or null in the cases where `IArtService` gives null.
    - It asks `IArtService.GetAlbumArtUri` or `GetPlaylistArtUri` for the `data:` string (already held in memory by `ArtService`), and keeps for each album or playlist ID the data string it made the blob from and the blob URL. The same ID with the same data
      string gives the same blob URL without a JS call.
    - A different data string for the same ID (the picture changed) makes a new blob and revokes the old one.
    - Calls for the same ID in flight share one request, as `ArtService` does.
    - Dispose revokes every blob it made.
- **JS module** (next to `AlbumArt`, as `AlbumArt.razor.js`; the service imports it with `GetComponentPath`, as `ThemeService` does): `Create(dataUri)` turns the `data:` string into a `Blob` and returns `URL.createObjectURL(blob)`; `Revoke(url)` calls
  `URL.revokeObjectURL`.
- **`AlbumArt` and `PlaylistArt`** ask `ArtBlobService` instead of `ArtService`; everything else in them stays (the reload on `ArtService.Changed`, `PreviewUri`, the default tile).

## Constraints

- No Blazor or MAUI type in `Presentation` (`IArtService` is unchanged).
- The `data:` string crosses the interop once per picture version; a page that shows 100 rows of the same album makes one call.
- Project rules: one class per file, no `Async` suffix without a sync twin, nothing inline in markup.

## How it is checked

- By hand, as before: the app started fresh, the same Organise to Library trip about 20 times, with the memory of the host and the WebView processes read before and after (old build: the host went to about 1.7 GB and the renderer to 420 MB).
- The dedup and revoke logic of the service is covered by a unit test with a fake `IJSRuntime`, if the plan finds that cheap; a test of the JS itself is not possible here (no component-test library).

## Left to the builder

- The exact file and interface names, and whether the service needs an interface (it has one user kind, the two components).
- How the data string is compared (equality or a stored hash) so a 27 KB comparison is not repeated at every render.
- Whether `Revoke` of a replaced blob waits a moment so a render in flight does not show a broken image.

## Built

Done 2026-12-17.

- **Where it lives (differs from the design above):** the logic is `ArtBlobService` in `Presentation` (`Services`), behind `IArtBlobService` and a store interface `IBlobUriStore`; the Windows app only holds the store, `JsBlobUriStore`, and its script
  `AlbumArt.razor.js` (`Create(dataUri)` and `Revoke(blobUri)`). The split lets the unit-test project, which cannot reference the MAUI app, test the logic (11 tests in `ArtBlobServiceTest`). Registered scoped in the Windows `MauiProgram`, as `IThemeService`
  is.
- **Keys:** an album has one blob at a time; a playlist has one blob for each version it is shown in, so two views of one playlist in two versions do not revoke each other's blob. Old playlist-version blobs stay until the page's scope ends.
- **Order of events:** a changed picture makes its new blob before the old one is revoked; a call that started later is never replaced by an older one; a picture that is removed revokes its blob and gives the default tile; a store failure gives null and is
  tried again at the next call.
- **Result, measured by hand with the installed build (started 9:47, read 10:04, after going back and forth between Organise and Library):** `NoxyPlayer.exe` 349 MB private, WebView2 renderer 92 MB, GPU process 148 MB. Before: the host about 1.7 GB and the
  renderer 420 MB after the same trips; the app starts at about 180 MB.
- **Known and left:** `AlbumArt` has no guard against a stale result when its album changes during a load; `JsBlobUriStore` can import its script more than once on a burst of first calls (a few unreleased handles); a failure of `IArtService` itself still
  reaches the caller.
- **Found on the way, not part of this change:** `ParameterRuleTest.NoOptionalParameter_IsANonNullableValueType` fails on `Playlist.razor` (`Id`), which this work does not touch.
