# Small art size Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The server serves a 192 px (setting) picture next to the full 1000 px one, made on the first request; lists, tables and rows in both apps ask for it.

**Architecture:** A new `ArtResolutionEnum { Full, Small }` travels from the components down to the API (`?resolution=Small`). The server keeps the small picture as a second file beside the full one, made from the stored thumbnail on first request (shared per picture) and removed with the full one. Every client layer that keys a picture (cache store, `ArtService`, `ArtBlobService`) adds the resolution to its key.

**Tech Stack:** .NET (ASP.NET Core API, Mediator, SkiaSharp), Blazor Hybrid (MAUI Windows and Android), xUnit v3 (`dotnet run --project <test project> -- -class "*Name"`; `dotnet test` is refused).

**Spec:** `docs/specs/mediaplayer/2026-12-17-small-art-size-design.md` (approved). Where this plan is more exact than the spec, the plan's detail is a ruling: the server storage gets `OpenSmallArt` / `SaveSmallArt` instead of a resolution parameter on every method (fewer changed callers, same behaviour).

## Global Constraints

- Never commit; `git add` new files. One class (or enum) per file; enum names end in `Enum`; no `!`; no `Async` suffix without a sync twin; no inline logic in Razor markup; `EditorRequired` not `required`; lowercase CSS classes.
- Parameter defaults in Razor: enums use a nullable parameter plus a `*Current` property (`Resolution` → `ResolutionCurrent` = `Small` when unset).
- Setting: `Art:SmallThumbnailMaxPixels`, `[Range(32, 2048)]`, default 192, in the API's `appsettings.json` next to `ThumbnailMaxPixels`.
- Small picture: JPEG quality 80 like the full one; the full picture and the embedded covers in local files are unchanged (`IArtService.GetAlbumArt(Guid)` stays full).
- Old server + new client and old client + new server both work with no extra code.
- Server deploy is run by the user (`Noxy.NET.MediaPlayer/deploy/deploy.ps1`); do not run it. Do not install on the phone without asking.
- Tests: unit `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"`; integration `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.IntegrationTest -- -class "*Name"`. Known unrelated failure: `ParameterRuleTest.NoOptionalParameter_IsANonNullableValueType`.

## Review Focus

- Two requests for the same missing small picture at once: one resize, both get the same bytes (test in Task 3).
- A picture replaced or deleted: the small file goes with it, so no stale small picture is served (Task 2 tests; a replace racing a first small request can save a stale small file once: accepted, noted in the spec's Built section).
- ETag per resolution: a 304 for one size is never taken for the other (Task 3).
- A source picture already at most 192 px: the small one is the same bytes, not re-encoded (Task 1).
- `resolution=Bogus` is a 400, not a 500 or the full picture (Task 3).
- The missing-picture rule: a 404 for either resolution is remembered for both (Task 4).

---

### Task 1: The enum, the setting, and the thumbnail overload

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Domain/Enums/ArtResolutionEnum.cs`
- Modify: `Noxy.NET.MediaPlayer.Application/Configurations/ConfigArt.cs`, `Application/Interfaces/Services/IThumbnailService.cs`, `Application/Services/ThumbnailService.cs`, `Noxy.NET.MediaPlayer.API/appsettings.json`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Art/ConfigArtTest.cs`, `.../Art/ThumbnailServiceTest.cs`

**Interfaces:**
- Produces: `enum ArtResolutionEnum { Full, Small }` (namespace as the other `Domain/Enums`); `ConfigArt.SmallThumbnailMaxPixels` (int, 192); `IThumbnailService.CreateThumbnail(byte[] image, int maxPixels)` (the existing one-argument method keeps working and uses `ThumbnailMaxPixels`).

- [ ] **Step 1: Write the failing tests.** `ConfigArtTest`: `SmallThumbnailMaxPixels_Default_Is192`; `SmallThumbnailMaxPixels_WithinRange_IsValid` / `_OutOfRange_IsInvalid` as the existing `ThumbnailMaxPixels` tests do (31 and 2049 invalid, 32 and 2048 valid). `ThumbnailServiceTest`: `CreateThumbnail_WithMaxPixels_ResizesTheLongestSideToIt` (a 400×200 picture at 192 gives 192×96), `CreateThumbnail_WithMaxPixels_JpegThatFitsIsReturnedUnchanged` (assert the same bytes), using the helpers the file already has.
- [ ] **Step 2: Run** `-class "*ConfigArtTest"` and `-class "*ThumbnailServiceTest"` (unit). Expected: compile errors, then FAIL.
- [ ] **Step 3: Implement.** The enum; the config property with its `[Range]`; `appsettings.json` `"SmallThumbnailMaxPixels": 192` in `Art`; the overload on the interface and service. The existing method calls the overload with `ThumbnailMaxPixels`; the private `Encode` and the fits-check take the limit as a parameter instead of reading the option.
- [ ] **Step 4: Run** both classes, then `-class "*HandlerAlbumArtSetTest"`. Expected: PASS.

### Task 2: Server storage keeps a small file beside the full one

**Files:**
- Modify: `Application/Interfaces/Services/IArtStorageService.cs`, `Noxy.NET.MediaPlayer.Persistence/Services/ArtStorageService.cs`
- Modify (fake): `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeArtStorageService.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.IntegrationTest/MediaPlayer/Art/ArtStorageServiceTest.cs`

**Interfaces:**
- Produces on `IArtStorageService`: `Stream? OpenSmallArt(Guid id)` (null when there is none); `Task SaveSmallArt(Guid id, byte[] jpeg, CancellationToken cancellationToken = default)`. `SaveArt` and `DeleteArt` now also delete the small file. Same atomic write (temporary name, move) and same "read whole, close at once" rule as the full picture.

- [ ] **Step 1: Tests.** `OpenSmallArt_NoSmall_IsNull`; `SaveSmallArt_ThenOpenSmallArt_ReturnsTheBytes_AndLeavesTheFullOne` (full bytes still read by `OpenArt`); `SaveArt_RemovesTheSmallOne`; `DeleteArt_RemovesBoth`; `SaveSmallArt_Twice_Replaces`.
- [ ] **Step 2: Run** `-class "*ArtStorageServiceTest"` (integration). Expected: compile errors, then FAIL.
- [ ] **Step 3: Implement** the two members and the extra deletes (small file name: the picture's file name with a `.small` stem suffix, e.g. `<id>.small.jpg`; the full file name is unchanged). `FakeArtStorageService` gets the same members over its dictionaries, with `SaveArt` / `DeleteArt` clearing the small one.
- [ ] **Step 4: Run** `-class "*ArtStorageServiceTest"` and the whole unit suite. Expected: PASS except the known failure.

### Task 3: The server makes and serves the small picture

**Files:**
- Create: `Application/Interfaces/Services/ISmallArtService.cs`, `Application/Services/SmallArtService.cs`
- Modify: `Application/ServiceCollectionExtensions.cs` (register), `Application/Queries/Metadata/QueryAlbumArt.cs`, `Application/Queries/Playlist/QueryPlaylistArt.cs`, `Application/Handlers/Metadata/Album/HandlerAlbumArt.cs`, `Application/Handlers/Playlist/HandlerPlaylistArt.cs`, `API/Controllers/AlbumController.cs`, `API/Controllers/PlaylistController.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Art/SmallArtServiceTest.cs` (new), `.../Art/HandlerAlbumArtTest.cs`, `Noxy.NET.Test/Noxy.NET.Test.IntegrationTest/MediaPlayer/Api/AlbumArtFlowTest.cs`, `.../Api/PlaylistArtFlowTest.cs`

**Interfaces:**
- Consumes: Task 1 `ArtResolutionEnum`, `CreateThumbnail(image, maxPixels)`, `SmallThumbnailMaxPixels`; Task 2 `OpenSmallArt` / `SaveSmallArt`.
- Produces: `ISmallArtService.GetSmall(Guid id, CancellationToken cancellationToken) → Task<byte[]?>` (the small picture's bytes: the saved file, else made from the full file, saved and returned; null when there is no full picture or it cannot be resized; calls for the same ID in flight share one resize). `QueryAlbumArt(Guid UserID, Guid AlbumID, string? IfNoneMatch, ArtResolutionEnum Resolution)` and `QueryPlaylistArt(Guid UserID, Guid PlaylistID, string? IfNoneMatch, ArtResolutionEnum Resolution)`. Controllers: `GET Album/{id}/Art?resolution=Small|Full` and `GET Playlist/{id}/Art?resolution=…` (default `Full`; an unknown value is a 400).

- [ ] **Step 1: Tests.** `SmallArtServiceTest` (fakes for storage and thumbnail): `GetSmall_NoFull_IsNull`; `GetSmall_FullOnly_MakesSavesAndReturnsTheSmall` (one `SaveSmallArt`, thumbnail called with `SmallThumbnailMaxPixels`); `GetSmall_SecondCall_ReadsTheSavedFile` (no second resize); `GetSmall_ManyAtOnce_ResizesOnce`; `GetSmall_ResizeFails_IsNullAndSavesNothing`. `HandlerAlbumArtTest`: `Small_ReturnsTheSmallBytes`; `Small_ETagDiffersFromFull_AndEachMatches304ForItsOwnSize`. Integration flow tests (album and playlist): small is smaller than the full one and a valid JPEG; the second request returns identical bytes; replacing the picture serves a new small one (not the old); `?resolution=Bogus` is 400; an old-style request with no query still gets the full picture.
- [ ] **Step 2: Run** `-class "*SmallArtServiceTest"` etc. Expected: compile errors, then FAIL.
- [ ] **Step 3: Implement.** `SmallArtService` (singleton) keeps a `ConcurrentDictionary<Guid, Lazy<Task<byte[]?>>>` for the in-flight work and removes its entry when done. Handlers branch on `Resolution`: `Full` as now, `Small` through `GetSmall`; the ETag for `Small` is computed so that it differs from the full one for the same picture (builder's choice, e.g. one extra stamp). Controllers add `[FromQuery] ArtResolutionEnum resolution = ArtResolutionEnum.Full` and pass it on.
- [ ] **Step 4: Run** the three unit classes and `-class "*AlbumArtFlowTest"`, `-class "*PlaylistArtFlowTest"` (integration), then both whole suites. Expected: PASS except the known failure.

### Task 4: The client keys pictures by resolution

**Files:**
- Modify: `Presentation/Interfaces/Services/IApiClient.cs`, `Presentation/Services/ApiClient.cs`, `Presentation/Interfaces/Stores/IArtCacheStore.cs`, `Noxy.NET.MediaPlayer.Storage/Stores/DiskArtCacheStore.cs`, `Presentation/Interfaces/Services/IArtService.cs`, `Presentation/Services/ArtService.cs`, `Presentation/Interfaces/Services/IArtBlobService.cs`, `Presentation/Services/ArtBlobService.cs`, `Presentation/Services/FileTagService.cs` (only if it calls a changed signature)
- Modify (fakes): `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeApiClient.cs`, `FakeArtCacheStore.cs`, `FakeArtService.cs`
- Test: `ArtServiceTest.cs`, `ArtBlobServiceTest.cs` (unit), `Noxy.NET.Test/Noxy.NET.Test.IntegrationTest/MediaPlayer/Presentation/DiskArtCacheStoreTest.cs`, the existing API client test class if one covers `GetAlbumArt`

**Interfaces:**
- Produces: `IApiClient.GetAlbumArt(Guid id, ArtResolutionEnum resolution)` and `GetPlaylistArt(Guid id, ArtResolutionEnum resolution)` (Small adds `?resolution=Small`, Full adds nothing). `IArtCacheStore`: `Get(Guid id, DateTime version, ArtResolutionEnum resolution)`, `Save(Guid id, DateTime version, ArtResolutionEnum resolution, byte[] bytes)` (replaces only that resolution's older copy), `Delete(Guid id)` and `Clear()` remove every resolution. Disk names: `<id>.<ticks>.jpg` (Full, unchanged) and `<id>.<ticks>.small.jpg`. `IArtService.GetAlbumArtUri(Guid, ArtResolutionEnum)`, `GetPlaylistArtUri(Guid, DateTime, ArtResolutionEnum)`; `GetAlbumArtVersion` and `GetAlbumArt(Guid)` (full bytes) unchanged. `IArtBlobService.GetAlbumUri(Guid, ArtResolutionEnum)`, `GetPlaylistUri(Guid, DateTime, ArtResolutionEnum)`; the blob key includes the resolution.

- [ ] **Step 1: Tests.** `DiskArtCacheStoreTest`: `Save_BothResolutionsOfOneVersion_KeepsBoth`; `Save_NewVersion_ReplacesOnlyThatResolution`; `Delete_RemovesBothResolutions`; `Clear_RemovesBoth`. `ArtServiceTest`: `GetAlbumArtUri_Small_AsksTheApiForSmall_AndCachesItApartFromFull`; `GetAlbumArtUri_SmallAndFullOfOneVersion_AreTwoRequests`; `GetAlbumArtUri_Small_MissingPicture_IsRememberedForFullToo`; `GetAlbumArt_Bytes_StaysFull`; `GetPlaylistArtUri_Small_AsksTheApiForSmall`. `ArtBlobServiceTest`: `GetAlbumUri_SmallAndFull_AreTwoBlobs`; the existing tests pass `Small`. An API client test (or a test with a recording handler, if the test project has one) that asserts the `resolution=Small` query is sent for Small and absent for Full.
- [ ] **Step 2: Run** `-class "*ArtServiceTest"`, `-class "*ArtBlobServiceTest"` (unit) and `-class "*DiskArtCacheStoreTest"` (integration). Expected: compile errors, then FAIL.
- [ ] **Step 3: Implement** the signatures above through the layers; `_loadingMap` and the blob `ArtKey` gain the resolution; `_missingMap` stays keyed by ID (a 404 means no picture, whatever the size); `RefreshAfterSync` and `Forget` keep working because the cache `Delete` removes both. Update the fakes.
- [ ] **Step 4: Run** both unit and integration whole suites, then build `Noxy.NET.MediaPlayer.Presentation`. Expected: PASS except the known failure; 0 warnings. The apps do not compile until Task 5 (their callers still use the old signatures): that is expected.

### Task 5: The apps ask for Small, with Full where the picture is large

**Files:**
- Modify: `WindowsApp/Components/MediaFiles/AlbumArt.razor`, `WindowsApp/Components/Playlists/PlaylistArt.razor`, `AndroidApp/Components/Home/AlbumArt.razor`, `AndroidApp/Components/Home/PlaylistArt.razor`
- Modify (call sites that show a picture larger than about 96 CSS px, add `Resolution="ArtResolutionEnum.Full"`): Windows `Components/Songs/SongHeader.razor` (cover is 2 × `--size-art-xxl`), `Components/MediaFiles/QueueList.razor` and `Components/Scaffolding/SidebarElement.razor` and `Components/Playlists/PlaylistCard.razor` (check the rendered size of each; only those over about 96 CSS px); Android `Components/Player/FullPlayer.razor`, `Components/Songs/SongEditor.razor`, `Components/Home/PlaylistTile.razor` (same check).

**Interfaces:**
- Consumes: Task 4 `IArtBlobService` signatures.
- Produces: `[Parameter] public ArtResolutionEnum? Resolution { get; set; }` on all four components with `private ArtResolutionEnum ResolutionCurrent => Resolution ?? ArtResolutionEnum.Small;` (grouped with the other expression-bodied members). A changed `Resolution` reloads the picture (the "loaded for" check compares the resolution too).

- [ ] **Step 1: Implement** the parameter and pass `ResolutionCurrent` to `GetAlbumUri` / `GetPlaylistUri`; add `Resolution="ArtResolutionEnum.Full"` to the call sites above after reading each one's rendered size. Add the `using` for the enum where a component needs it (or the imports file).
- [ ] **Step 2: Build the Windows app** into a scratch folder (`-p:OutDir=<scratchpad>/appout/`) and the Android Release app (`dotnet build <AndroidApp csproj> -c Release -p:AndroidSdkDirectory=C:/Android/sdk/ -p:JavaSdkDirectory="C:/Program Files/Microsoft/jdk-21.0.13.103-hotspot"`). Expected: 0 errors, 0 warnings.
- [ ] **Step 3: Run** the whole unit suite and `-class "*FrontendAlbumArtFlowTest"` (integration). Expected: PASS except the known failure.

### Task 6: Ship and measure

- [ ] **Step 1:** Publish the Windows build to the scratchpad; ask the user to close NoxyPlayer, then `robocopy /E` it over `C:\Users\Noxy\AppData\Local\Programs\NoxyPlayer\` (no purge; never touch `google.local.json` or `NoxyPlayer.exe.WebView2`).
- [ ] **Step 2:** Tell the user the server must be deployed (they run `deploy.ps1`); the apps work against the old server too (they just get full pictures).
- [ ] **Step 3:** After the server is deployed, have the user repeat the Organise↔Library trip; read the host and renderer memory (figures to beat: host about 350 MB, renderer 92 MB). Ask before installing on the phone; then `adb shell dumpsys meminfo` while scrolling.
- [ ] **Step 4:** Add a "Built" section to the spec (what was built, measured results, the accepted replace-vs-first-small-request race). After the user confirms, delete this plan and its ledger (naming the files first) and the first plan and ledger from earlier today.
