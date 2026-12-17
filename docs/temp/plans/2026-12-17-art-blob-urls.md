# Album art as blob URLs Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Windows app shows album and playlist pictures through short `blob:` URLs made once per picture, so a render never carries the picture.

**Architecture:** The logic (one blob per ID and picture version, replace and revoke, share calls in flight) is a platform-neutral class in `Presentation` that works through a small store interface; the Windows app implements the store with a JS module (`URL.createObjectURL`). `AlbumArt` and `PlaylistArt` ask the new service instead of `IArtService`. This is a refinement of the spec: it puts the service in `Presentation` (not the Windows app) so the unit-test project, which cannot reference the MAUI app, can test it; the store is the Windows-only part.

**Tech Stack:** .NET 11, Blazor Hybrid (MAUI, WebView2), xunit v3, a JS module next to a component.

**Spec:** `docs/specs/mediaplayer/2026-12-17-art-blob-urls-design.md`

## Global Constraints

- No Blazor, MAUI or browser type in `Presentation`; `IArtService` and its `data:` addresses are unchanged (the Android app keeps using them).
- `PreviewUri` stays a `data:` address.
- The `data:` string crosses to JS once per picture version, not once per row or render.
- One class per file; no `Async` suffix on a method without a sync twin; no inline logic in Razor markup; `is null`, no `!`; switch statements list every case.
- Never commit: `git add` new files only. Unit tests run with `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*ArtBlobServiceTest"` (`dotnet test` is refused).
- The Windows app is built into a scratch folder while the user's app runs: `dotnet build <WindowsApp csproj> -p:OutDir=<scratchpad>/appout/`.

## Review Focus

- The album's picture changes while rows still show the old blob: the new blob is made before the old one is revoked, so no row shows a broken image (Task 1 test).
- `IArtService` returns null after it gave a picture (the picture was removed): the old blob is revoked and null returned, so the default tile shows (Task 1 test).
- Two calls for the same ID at the same moment (a table renders many rows of one album): one blob, one store call (Task 1 test).
- The store fails (the WebView is gone or the script throws): the call returns null and caches nothing, so the next call tries again (Task 1 test).
- The service is disposed twice, or used after being disposed: no second revoke, no exception (Task 1 test).

---

### Task 1: `ArtBlobService` (Presentation, unit-tested)

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Interfaces/Services/IBlobUriStore.cs`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Interfaces/Services/IArtBlobService.cs`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Services/ArtBlobService.cs`
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeBlobUriStore.cs`
- Modify: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeArtService.cs` (a `PlaylistUriMap`: `Dictionary<Guid, string?>`, returned by `GetPlaylistArtUri`; `GetAlbumArtUri` also counts calls in a new `UriRequestList`)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/ArtBlobServiceTest.cs`

**Interfaces:**
- Produces:
  - `IBlobUriStore : IAsyncDisposable` with `Task<string> Create(string dataUri)` (a `blob:` address; throws when it cannot) and `Task Revoke(string blobUri)`.
  - `IArtBlobService : IAsyncDisposable` with `Task<string?> GetAlbumUri(Guid albumID)` and `Task<string?> GetPlaylistUri(Guid playlistID, DateTime version)`; null in the cases where `IArtService` gives null, and when the store fails.
  - `ArtBlobService(IArtService serviceArt, IBlobUriStore storeBlobUri) : IArtBlobService`.
- Consumes: `IArtService.GetAlbumArtUri(Guid)` and `GetPlaylistArtUri(Guid, DateTime)` (data address or null).

- [ ] **Step 1: Write the failing tests** in `ArtBlobServiceTest.cs`, with `FakeBlobUriStore` (records `CreateList` of data strings and `RevokeList` of blob addresses in call order, returns `blob:fake/{n}`, and a `FailCreate` flag that makes `Create` throw `InvalidOperationException`). Tests (names and assertions):
  - `GetAlbumUri_NoPicture_ReturnsNullAndMakesNoBlob`: `Assert.Null(uri)`; `Assert.Empty(store.CreateList)`.
  - `GetAlbumUri_Picture_ReturnsBlobUri`: starts with `blob:`; `store.CreateList` has the `data:` string once.
  - `GetAlbumUri_SamePictureTwice_MakesOneBlob`: same address both times; `Assert.Single(store.CreateList)`.
  - `GetAlbumUri_ManyRowsAtOnce_MakesOneBlob`: `Task.WhenAll` of 50 calls for one album, with the fake art service slowed by a `TaskCompletionSource` gate; all 50 results equal; `Assert.Single(store.CreateList)`.
  - `GetAlbumUri_PictureChanged_MakesNewBlobThenRevokesOld`: the first address ends up in `RevokeList` exactly once, and the new `Create` happened before that `Revoke` (compare the store's single ordered `CallList` of `"create"` and `"revoke"`).
  - `GetAlbumUri_PictureRemoved_RevokesOldAndReturnsNull`.
  - `GetAlbumUri_StoreFails_ReturnsNullAndTriesAgainNextTime`: with `FailCreate` set, null; then cleared, a blob address.
  - `GetPlaylistUri_Picture_ReturnsBlobUri_AndAnAlbumWithTheSameIDIsSeparate` (a playlist ID and an album ID that are equal give two blobs).
  - `DisposeAsync_RevokesEveryBlobOnce`: dispose twice; `RevokeList` has each address once; `GetAlbumUri` after dispose returns null.
- [ ] **Step 2: Run** `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*ArtBlobServiceTest"`. Expected: build fails or tests fail, because the types do not exist.
- [ ] **Step 3: Implement** `IBlobUriStore`, `IArtBlobService` and `ArtBlobService`. One map from `(kind, ID)` to the data string and blob address it was made from, and one map from the same key to the `Lazy<Task<string?>>` in flight (as `ArtService.Share` does); the data strings compare with `string.Equals(..., StringComparison.Ordinal)`. A change or a removal revokes the old address only after the new one exists. A store failure is caught (`Exception`), returns null, and leaves the maps as they were. Guard the maps with a `Lock`; after `DisposeAsync` every call returns null.
- [ ] **Step 4: Run** the same command. Expected: all `ArtBlobServiceTest` tests pass.
- [ ] **Step 5:** `git add` the new files (no commit).

### Task 2: The Windows store (JS module and `JsBlobUriStore`) and registration

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp/Components/MediaFiles/AlbumArt.razor.js`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp/Services/JsBlobUriStore.cs`
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp/MauiProgram.cs`

**Interfaces:**
- Consumes: `IBlobUriStore`, `IArtBlobService`, `ArtBlobService` (Task 1); `IJSRuntime.GetComponentPath(typeof(AlbumArt), local: true)` (`Shared.UI` extension, as `BreakpointWatcher` uses it).
- Produces: scoped registrations `IBlobUriStore` → `JsBlobUriStore` and `IArtBlobService` → `ArtBlobService`.

- [ ] **Step 1:** `AlbumArt.razor.js` exports `Create(dataUri)` (an async function: `fetch(dataUri)`, `blob()`, return `URL.createObjectURL(blob)`) and `Revoke(blobUri)` (`URL.revokeObjectURL`).
- [ ] **Step 2:** `JsBlobUriStore(IJSRuntime runtime) : IBlobUriStore` loads the module once (`import`, like `ThemeService.GetModule`), calls `Create` and `Revoke` through it, and releases the module in `DisposeAsync`; `JSDisconnectedException` and `JSException` on `Revoke` and on dispose are swallowed (the page is gone, the blobs went with it), on `Create` they propagate (the service turns them into null).
- [ ] **Step 3:** In `MauiProgram.cs` register `builder.Services.AddScoped<IBlobUriStore, JsBlobUriStore>();` and `builder.Services.AddScoped<IArtBlobService, ArtBlobService>();` (scoped, like `IThemeService`: `IJSRuntime` belongs to the WebView).
- [ ] **Step 4:** Build into the scratch folder (see Global Constraints). Expected: `Build succeeded`, 0 errors.
- [ ] **Step 5:** `git add` the new files.

### Task 3: `AlbumArt` and `PlaylistArt` use the blob service

**Files:**
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp/Components/MediaFiles/AlbumArt.razor`
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp/Components/Playlists/PlaylistArt.razor`

**Interfaces:**
- Consumes: `IArtBlobService.GetAlbumUri(Guid)` and `GetPlaylistUri(Guid, DateTime)` (Task 1), still `IArtService.Changed` for the reload.

- [ ] **Step 1:** In `AlbumArt`, inject `IArtBlobService ServiceArtBlob` and call `GetAlbumUri` where `ServiceArt.GetAlbumArtUri` is called now; keep the `Changed` subscription, `PreviewUri` and everything else.
- [ ] **Step 2:** In `PlaylistArt`, the same with `GetPlaylistUri(picture.ID, picture.Version)`.
- [ ] **Step 3:** Build into the scratch folder. Expected: `Build succeeded`, 0 errors. Run the whole unit-test project (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`). Expected: no failures.
- [ ] **Step 4:** Add a "Built" section to the spec: the service lives in `Presentation` with a store in the Windows app, and the measured result of Task 4.

### Task 4: Install and measure (by hand, with the user)

- [ ] **Step 1:** Publish and install as before: `dotnet publish <WindowsApp csproj> -c Release -r win-x64 --self-contained -o <scratchpad>/publish/`, then, with NoxyPlayer closed, `robocopy <scratchpad>/publish C:\Users\Noxy\AppData\Local\Programs\NoxyPlayer /E` (no purge; `google.local.json` and the `NoxyPlayer.exe.WebView2` profile stay).
- [ ] **Step 2:** The user starts the app, plays a song, and goes back and forth between Organise and Library about 20 times. Read the private memory of `NoxyPlayer.exe` and of the WebView2 gpu and renderer processes before and after. Expected: far below the old figures (host about 1.7 GB, renderer 420 MB); a gcdump (`dotnet-gcdump collect`) no longer shows a `char[]` or `byte[]` of tens of MB.
- [ ] **Step 3:** Delete the finished plan and its ledgers (`docs/temp/plans/2026-12-17-art-blob-urls.md`), as the project instructions say, once the user confirms the result.
