# Art blobs keyed by version, and the Android app: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `ArtBlobService` keys blobs by (kind, ID, version) and asks for a picture's data only when it has no blob for that version; `ArtService` stops keeping data strings; the Android app shows its pictures through the same service.

**Architecture:** `IArtService` gets a cheap `GetAlbumArtVersion`; `ArtService` drops its `_readyMap` and builds a data address only when asked; `ArtBlobService` loses its stale-result logic because a changed picture is a new key; the Android app gets its own small `IBlobUriStore` (JS) and registrations.

**Tech Stack:** .NET 11, Blazor Hybrid (MAUI: WebView2 on Windows, Android WebView), xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-12-17-art-blob-by-version-and-android-design.md` (follows `2026-12-17-art-blob-urls-design.md`)

## Global Constraints

- No Blazor or MAUI type in `Presentation`. `IArtService.GetAlbumArt` (bytes) stays for `MediaSessionBridge` and `FileTagService`; `PreviewUri` stays a `data:` address.
- Neither `ArtService` nor `ArtBlobService` keeps a picture's data string after the blob exists.
- Old versions of a picture keep their blob until the page's scope ends (never revoked earlier); dispose revokes all, once.
- Repository rules: one class per file, no `!`, no `Async` suffix without a sync twin, no inline logic in Razor markup, never commit (`git add` new files), `dotnet test` is refused: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"`. The integration project runs the same way and has timing-dependent flakiness: rerun a failing class alone before calling a regression.
- Known unrelated failure: `ParameterRuleTest.NoOptionalParameter_IsANonNullableValueType` (`Playlist.razor` `Id`) fails before this work.
- Windows app builds into a scratch folder while the user's app runs: `dotnet build <WindowsApp csproj> -p:OutDir=<scratchpad>/appout/`. Android compile check (not install): `dotnet build <AndroidApp csproj> -c Release -p:AndroidSdkDirectory=C:/Android/sdk/ -p:JavaSdkDirectory="C:/Program Files/Microsoft/jdk-21.0.13.103-hotspot"`. The phone is the user's: build, but do not install without asking.

## Review Focus

- A playlist shown in two versions at once keeps both blobs (neither revoked) (Task 2 test).
- An album whose picture is removed (version becomes null) gives null and leaves no half-made state; the old blob stays until dispose (Task 2 test).
- Many rows of one album at once: one version lookup result shared, one data read, one blob (Task 2 test).
- The data read or the store fails: null, nothing remembered, tried again at the next call (Task 2 test).
- An album the sync reports changed raises `Changed` even when only `GetAlbumArtVersion` ever asked about it (Task 1 test).

---

### Task 1: `IArtService.GetAlbumArtVersion`, and `ArtService` without data strings

**Files:**
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Interfaces/Services/IArtService.cs`
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Services/ArtService.cs`
- Modify: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeArtService.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/ArtServiceTest.cs`

**Interfaces:**
- Produces: `Task<DateTime?> GetAlbumArtVersion(Guid albumID)` on `IArtService`: the album's `TimeArtModified`; null for an unknown album or one with no picture. Records the version as known (as `GetAlbumArtUri` does), so a sync still notices a change.
- `FakeArtService` gains `Dictionary<Guid, DateTime?> VersionMap` (a version given here wins; an album with picture bytes in `PictureMap` and no entry has `DateTime.UnixEpoch`; one without bytes has null), `List<Guid> VersionRequestList`, and `List<Guid> UriRequestList` (every `GetAlbumArtUri` / `GetPlaylistArtUri` call's ID, in order).

- [ ] **Step 1: Write the failing tests** in `ArtServiceTest.cs`:
  - `GetAlbumArtVersion_AnUnknownAlbum_IsNull`
  - `GetAlbumArtVersion_AnAlbumWithNoArtTime_IsNull`
  - `GetAlbumArtVersion_AnAlbumWithPicture_IsItsArtTime_AndMakesNoRequest` (`Assert.Equal(FirstVersion, version)`; `Assert.Empty(_api.AlbumArtRequestList)`)
  - `Changed_IsRaised_WhenTheVersionWasOnlyAskedThroughGetAlbumArtVersion` (like `Changed_IsRaised_WhenAnAlbumsArtTimeChangesInTheMetadataSync`, but asks only `GetAlbumArtVersion` before `SetArtTime` and `_sync.RaiseChanged()`)
- [ ] **Step 2: Run** `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*ArtServiceTest"`. Expected: build fails (no `GetAlbumArtVersion`).
- [ ] **Step 3: Implement.** Add the method to `IArtService` (with the comment style of its neighbours) and to `ArtService` (looks the album up in the metadata list as `GetAlbumArtUri` does, and sets `_knownMap[albumID]`; share the lookup between the two methods). In `ArtService`: remove `_readyMap`; the shared work (`Share`, `Load`) now yields the picture's bytes (`Task<byte[]?>`, from the device copy, else the download saved to it); `GetAlbumArtUri` and `GetPlaylistArtUri` build `DataUriPrefix + Base64` from those bytes when called; `GetAlbumArt` returns the bytes directly, with no base64 round trip. `RefreshAfterSync` and `Forget` stop touching `_readyMap`. The missing-picture (`_missingMap`), failure and shared-request rules are unchanged. Update `FakeArtService` as listed under Interfaces.
- [ ] **Step 4: Run** the `ArtServiceTest` class, then the whole unit suite, then `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.IntegrationTest -- -class "*FrontendAlbumArtFlowTest"`. Expected: everything passes except the known unrelated failure.
- [ ] **Step 5:** `git add` new files (no commit).

### Task 2: `ArtBlobService` keyed by version

**Files:**
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Services/ArtBlobService.cs`
- Modify: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/ArtBlobServiceTest.cs`
- Modify: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeBlobUriStore.cs` (only if a test needs a new hook)

**Interfaces:**
- Consumes: `IArtService.GetAlbumArtVersion` (Task 1), `GetAlbumArtUri(Guid)`, `GetPlaylistArtUri(Guid, DateTime)`, `IBlobUriStore.Create/Revoke`.
- Produces: `IArtBlobService` unchanged (`GetAlbumUri(Guid)`, `GetPlaylistUri(Guid, DateTime)`); the key is `(ArtKindEnum, Guid, DateTime)`.

- [ ] **Step 1: Rewrite the tests** (the existing ones whose meaning changes, plus the new ones), using `FakeArtService.VersionMap` and `UriRequestList`:
  - `GetAlbumUri_NoVersion_ReturnsNullAndAsksForNoData` (`Assert.Empty(_art.UriRequestList)`; no blob)
  - `GetAlbumUri_Picture_ReturnsBlobUri` (as now)
  - `GetAlbumUri_SameVersionTwice_MakesOneBlobAndReadsTheDataOnce` (`Assert.Single(_art.UriRequestList)`; same address both times)
  - `GetAlbumUri_ManyRowsAtOnce_MakesOneBlobAndReadsTheDataOnce` (50 calls through `_art.Gate`; one `Create`, one data request)
  - `GetAlbumUri_NewVersion_MakesNewBlobAndKeepsTheOld` (`Assert.Empty(_store.RevokeList)`, two `Create` calls, different addresses; the old version asked for again would not apply: albums ask for the current version only)
  - `GetAlbumUri_PictureRemoved_ReturnsNull_AndKeepsTheOldBlobUntilDispose` (version becomes null: null, `Assert.Empty(_store.RevokeList)`; after `DisposeAsync` the old address is revoked once)
  - `GetAlbumUri_StoreFails_ReturnsNullAndTriesAgainNextTime` (as now)
  - `GetAlbumUri_DataReadFails_ReturnsNullAndTriesAgainNextTime` (the fake art service throws once; null, then a blob)
  - `GetPlaylistUri_TwoVersionsOfOnePlaylist_KeepBothBlobs` (as now) and `GetPlaylistUri_Picture_ReturnsBlobUri_AndAnAlbumWithTheSameIDIsSeparate` (as now)
  - `DisposeAsync_RevokesEveryBlobOnce` (as now)
  - Remove `GetAlbumUri_PictureChangesWhileBlobIsBeingMade_...` (a changed picture is another key now).
- [ ] **Step 2: Run** `-class "*ArtBlobServiceTest"`. Expected: the version-related tests fail (the service still keys by ID and asks for data first).
- [ ] **Step 3: Implement.** `ArtBlobService` keeps two maps keyed by `ArtKey(Kind, ID, Version)`: `_madeMap` (key to blob address) and `_makingMap` (key to `Lazy<Task<string?>>`). Albums: `GetAlbumArtVersion` first (null: return null); playlists use the given version. If a blob exists for the key return it; else one shared request reads the data (`GetAlbumArtUri` or `GetPlaylistArtUri`), calls `Create`, records the address, and returns it. A read or store failure (`Exception`) returns null and records nothing. Remove `Made`, `Making`, `_ticket` and the stale-result branch. Dispose revokes every recorded blob once, and later calls return null; a blob made after dispose is revoked.
- [ ] **Step 4: Run** the class, then the whole unit suite. Expected: pass (known unrelated failure aside). Build the Windows app into the scratch folder: `Build succeeded`, 0 warnings.
- [ ] **Step 5:** `git add` new files (no commit).

### Task 3: The Android app

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/Components/Home/AlbumArt.razor.js` (`Create(dataUri)` and `Revoke(blobUri)`, the same two functions as the Windows script)
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/Services/JsBlobUriStore.cs` (`IBlobUriStore` over `IJSRuntime`, importing `JS.GetComponentPath(typeof(AlbumArt), local: true)`; same behaviour as the Windows `JsBlobUriStore`: `Revoke` and dispose swallow `JSDisconnectedException` and `JSException`)
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/MauiProgram.cs` (scoped `IBlobUriStore` to `JsBlobUriStore` and `IArtBlobService` to `ArtBlobService`)
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/Components/Home/AlbumArt.razor` and `Components/Home/PlaylistArt.razor`

**Interfaces:**
- Consumes: `IBlobUriStore`, `IArtBlobService`, `ArtBlobService` (Task 2).

- [ ] **Step 1:** Create the script and the store, register both services (scoped, like the Windows app).
- [ ] **Step 2:** `AlbumArt.razor` injects `IArtBlobService ServiceArtBlob` and calls `GetAlbumUri(id)` where it calls `ServiceArt.GetAlbumArtUri(id)` (it keeps `ServiceArt` for `Changed`); `PlaylistArt.razor` injects `IArtBlobService` instead of `IArtService` and calls `GetPlaylistUri(picture.ID, picture.Version)`.
- [ ] **Step 3:** Compile-check the Android app (command under Global Constraints). Expected: `Build succeeded`, 0 errors, and no new warnings from these files.
- [ ] **Step 4:** `git add` new files (no commit).

### Task 4: Install, measure, and close out (with the user)

- [ ] **Step 1:** Publish the Windows app (`dotnet publish <WindowsApp csproj> -c Release -r win-x64 --self-contained -o <scratchpad>/publish3/`); with NoxyPlayer closed, copy it over `C:\Users\Noxy\AppData\Local\Programs\NoxyPlayer` with `robocopy /E` (no purge; `google.local.json` and the `NoxyPlayer.exe.WebView2` profile stay).
- [ ] **Step 2:** The user repeats the Organise and Library trip about 20 times; read the host, renderer and GPU private memory. Expected: host about 350 MB or less, renderer about 92 MB or less (the figures to keep).
- [ ] **Step 3:** Ask the user before installing the Android build (`-t:Install` with the command in the notes); on the phone check the lists, queue, search and player pictures, replace an album picture, and read `adb shell dumpsys meminfo com.noxy.net.mediaplayer` while scrolling the library.
- [ ] **Step 4:** Add a "Built" section to the spec, and delete the finished plan and its ledger (`docs/temp/plans/2026-12-17-art-blob-by-version-and-android.md`, `docs/temp/ledger-art-blob-by-version-and-android.md`) once the user confirms (name the files first).
