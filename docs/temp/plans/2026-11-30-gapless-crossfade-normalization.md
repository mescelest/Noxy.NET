# Gapless, Crossfade and Volume Normalization Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Songs change without a gap (optionally crossfaded) and play at an even loudness, measured on the server at upload.

**Architecture:** The server measures integrated loudness with ffmpeg `ebur128` at upload and stores it on the media file. The client turns it into a gain (`PlaybackGain`) applied on top of the user's volume. `AudioPlayer` (Windows) holds two `MediaPlayer` slots: `PlayerService` preloads the next file into the idle slot, and the player swaps or crossfades to it when the current one ends.

**Tech Stack:** .NET 10, EF Core (SQLite), Fluxor-free Presentation services, MAUI Windows (`Windows.Media.Playback`), xunit v3, ffmpeg (external binary on the API host).

**Spec:** `docs/specs/mediaplayer/2026-11-30-gapless-crossfade-normalization-design.md`

## Global Constraints

- Windows client and API only. Nothing for Android; `IAudioPlayer` stays platform-free.
- No backfill of existing files and no compatibility fallbacks (pre-production). A file with null loudness plays at unity gain.
- An upload must never fail because loudness could not be measured: log a warning without a path and store null.
- Settings (per user, read by the playing device): `NormalizeVolume` bool default `true`; `LoudnessTarget` int −23..−10 default `-18`; `CrossfadeSeconds` int 0..12 default `0` (0 = gapless).
- Gain: `gainDb = target − loudness`; output volume `= clamp(userVolume × 10^(gainDb/20), 0, 1)`. The user's own volume (stored, shown, reported to other devices) is never the gain-adjusted one.
- Next, Previous, picking a song and seeking cut immediately: no crossfade.
- If the next file is not on the device, fall back to today's stop/load/play.
- One class per file; logical classes with behaviour, not helpers; user-facing text in the resx files (the song wording rule applies to mediaplayer UI text); never commit, `git add` new files only; new CSS variables are not needed.
- Unit tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"` (no filter runs all). The App is compile-checked into a scratch folder, see the memory note `reference_running-tests-and-app-build`.

## Review Focus

- A silent or unmeasurable file (ffmpeg reports `-inf`): loudness is stored as null, not as a huge gain.
- A very quiet file asks for a gain above full volume: the output volume is clamped to 1.0, never above.
- The queue changes after a preload (item removed, reordered, a different item added next): the preload is dropped and redone for the new next item, and `Advanced` always advances to the item that was actually preloaded.
- A tag write needs the preloaded file (`ReleaseForWrite`): the preload is cleared first so the write can happen, then redone.
- Repeat-one (or a one-song queue with repeat): the same file is preloaded again and the transition still works.
- The user presses Next, or stops, while a crossfade is running: both files are released and nothing keeps playing.
- ffmpeg missing, failing or timing out: upload succeeds with null loudness.

---

### Task 1: Settings

**Files:**
- Modify: `Noxy.NET.MediaPlayer.Domain/Declarations/SettingKey.cs`, `SettingCatalog.cs`
- Modify: `Noxy.NET.MediaPlayer.Presentation/Interfaces/Services/ISettingService.cs` and its implementation in `Presentation/Services/`
- Modify: `Noxy.NET.MediaPlayer.App/Components/Settings/SettingList.razor` (`LabelOf`, `UnitOf`, `HelpOf`), `App/Resources/AppTexts.resx` and its designer
- Modify: `Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeSettingService.cs`
- Test: the existing setting catalog and setting service tests (find them next to `FakeSettingListStoreTest`/service tests; add cases there)

**Interfaces:**
- Produces: `SettingKey.NormalizeVolume`, `SettingKey.LoudnessTarget`, `SettingKey.CrossfadeSeconds` (const strings, same text as the name); `SettingCatalog.NormalizeVolume` (`SettingDeclarationBoolean`, default true), `SettingCatalog.LoudnessTarget` (`SettingDeclarationInteger(…, -18, -23, -10)`), `SettingCatalog.CrossfadeSeconds` (`SettingDeclarationInteger(…, 0, 0, 12)`), all three in `DeclarationList`.
- Produces: `ISettingService.GetNormalizeVolume(): Task<bool>`, `GetLoudnessTarget(): Task<int>`, `GetCrossfadeSeconds(): Task<int>`.

- [ ] **Step 1: Write failing tests.** `SettingCatalog.Find("CrossfadeSeconds")` is not null with `Default == 0`; `ReadValue(null)` of `LoudnessTarget` is `-18`; `ParseValue` of `-9` and `-24` throws for `LoudnessTarget` and of `13` for `CrossfadeSeconds`; the `Fingerprint` differs from the one before (assert it is not equal to a hash computed from the old five keys is unnecessary: assert `DeclarationList` contains the three keys). Add a service test that `GetCrossfadeSeconds()` returns the saved value and `0` when none is saved, following the existing `GetPrefetchCount` tests.
- [ ] **Step 2: Run** `-class "*Setting*"`. Expected: FAIL (members missing).
- [ ] **Step 3: Implement** the keys, declarations, the three getters (copy the shape of `GetPrefetchCount`/`GetUpdateFileMetadata`), the fake's members, and the settings page: label texts via `LabelOf`, `UnitOf` returns `"s"` for `CrossfadeSeconds` and `" LUFS"` for `LoudnessTarget`, `HelpOf` one line each (what 0 means for crossfade; that normalization needs files uploaded after this feature).
- [ ] **Step 4: Run** `-class "*Setting*"`. Expected: PASS.
- [ ] **Step 5:** `git add` any new files.

### Task 2: LoudnessLufs on the media file

**Files:**
- Modify: `Domain/Entities/EntityMediaFile.cs`, `Persistence/Tables/Media/TableMediaFile.cs`, `Persistence/Mappers/EntityToTableMapper.cs`, `TableToEntityMapper.cs` (the media file mapping, next to the metadata `Duration` lines), `Domain/Responses/Media/ResponseMediaFile.cs`, `Domain/Extensions/EntityMediaFileExtension.cs`
- Create: a migration `AddLoudnessLufs` in `Persistence/Migrations` (run `dotnet ef migrations add AddLoudnessLufs` against the Persistence project with the API as startup project; the plan allows running it)
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Media/` (the existing `ToResponse` tests; find with `grep -l "ToResponse" -r`)

**Interfaces:**
- Produces: `double? LoudnessLufs { get; set; }` on `EntityMediaFile` and `TableMediaFile`; `double? LoudnessLufs { get; init; }` on `ResponseMediaFile`.

- [ ] **Step 1: Write failing test:** `ToResponse_CarriesLoudnessLufs` (entity with `-14.2` gives a response with `-14.2`; null stays null).
- [ ] **Step 2: Run** the test class. Expected: FAIL (does not compile).
- [ ] **Step 3: Implement** the properties, both mapper directions, `ToResponse`, then the migration. The snapshot and designer files are generated; do not hand-edit.
- [ ] **Step 4: Run** the test class and the whole unit suite. Expected: PASS.
- [ ] **Step 5:** `git add` the migration files.

### Task 3: Measuring loudness at upload

**Files:**
- Create: `Application/Configurations/ConfigLoudness.cs` (section `"Loudness"`: `FfmpegPath` default `"ffmpeg"`, `TimeoutSeconds` `[Range(1, 600)]` default 60), `Application/Interfaces/Services/ILoudnessMeasurementService.cs`, `Application/Services/LoudnessMeasurementService.cs`, `Application/Models/Upload/LoudnessReport.cs`
- Modify: `Application/Models/Upload/UploadProcessor.cs` (constructor and `Complete`), the service registration in `Application/ServiceCollectionExtensions.cs` (follow how `ConfigArt` and the tag services are registered), `API/appsettings.json` (a `Loudness` section)
- Create: `Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeLoudnessMeasurementService.cs`
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Services/LoudnessReportTest.cs`, and the existing upload processor tests (`MediaPlayer/Upload/`)

**Interfaces:**
- Produces: `ILoudnessMeasurementService.Measure(string path, CancellationToken cancellationToken): Task<double?>` — the integrated loudness in LUFS, or null when it cannot be measured.
- Produces: `LoudnessReport.Parse(string ffmpegStderr): double?` (static, in its own class) — reads the `I:` value from the `Summary:` block of the `ebur128` output (`    I:         -14.2 LUFS`); null when absent, `-inf`, or below −70.

- [ ] **Step 1: Write failing tests** (`LoudnessReportTest`): a recorded summary with `I:         -14.2 LUFS` parses to `-14.2`; `I:         -inf LUFS` gives null; text without a summary gives null; `I: -70.0 LUFS` gives null. Upload tests: with `FakeLoudnessMeasurementService` returning `-12.5` the stored media file has `LoudnessLufs == -12.5`; returning null stores null and the upload result is still a success; the fake throwing a non-cancellation exception also stores null and succeeds, and a warning is logged.
- [ ] **Step 2: Run** `-class "*LoudnessReport*"` and `-class "*UploadProcessor*"`. Expected: FAIL.
- [ ] **Step 3: Implement** `LoudnessReport.Parse` with a compiled regex on the last `I:` line after `Summary:`. `LoudnessMeasurementService` runs `ffmpeg -nostats -hide_banner -i <path> -af ebur128=peak=none -f null -` with `ProcessStartInfo.ArgumentList` (no shell, path as an argument), reads stderr, kills the process on timeout or cancellation, and returns null when the process cannot start or exits non-zero. `UploadProcessor.Complete` measures the file after `Promote`/before the commit using the file's final path (the same one the tag reader reads from; read `ReadTags` to see which path is valid), wrapped so any exception other than cancellation logs a warning with the exception type only and yields null. Set `file.LoudnessLufs`.
- [ ] **Step 4: Run** both classes, then the whole unit suite. Expected: PASS.
- [ ] **Step 5:** one skipped-unless-installed test `LoudnessMeasurementServiceTest.Measure_RealFfmpeg_ReturnsAValue` that generates a one-second sine with ffmpeg into a temp file and expects a non-null value; skip (`Assert.Skip`) when `ffmpeg` is not on the path. `git add` new files.

### Task 4: PlaybackGain and applying it

**Files:**
- Create: `Presentation/Models/PlaybackGain.cs`
- Modify: `Presentation/Services/PlayerService.cs` (`ApplyVolume`, `ResolveVolume` callers around `playerAudio.SetVolume`)
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/PlaybackGainTest.cs`, `PlayerServiceTest.cs`

**Interfaces:**
- Produces: `PlaybackGain` (sealed record or class): `static PlaybackGain None`; `static PlaybackGain From(double? loudnessLufs, int targetLufs)`; `double Apply(double userVolume)` returning `clamp(userVolume × 10^(gainDb/20), 0, 1)`; null loudness gives `None` (`Apply` returns the volume unchanged).
- Consumes: Task 1 getters; `ResponseMediaFile.LoudnessLufs` from Task 2 via `IMetadataStore.GetMediaFile(Guid)`.

- [ ] **Step 1: Write failing tests** (`PlaybackGainTest`, floats compared with a tolerance, never `==`): loudness −24 with target −18 and volume 0.25 gives ≈0.5 (gain +6 dB ≈ ×1.995); loudness −10, target −18, volume 1.0 gives ≈0.398; loudness −30, target −18, volume 0.9 clamps to exactly 1.0; null loudness gives the volume unchanged; volume 0 stays 0. `PlayerServiceTest`: with `NormalizeVolume` true, a current file with loudness −24, target −18 and user volume 50 makes the fake player's `Volume` ≈ `0.99`; with `NormalizeVolume` false it is `0.5`; `PlayerService.Volume` (the user's) is `0.5` in both.
- [ ] **Step 2: Run** `-class "*PlaybackGain*"` and `-class "*PlayerService*"`. Expected: FAIL.
- [ ] **Step 3: Implement** `PlaybackGain`, and in `PlayerService` one private method `OutputVolume(Guid? mediaFileID, double userVolume)` that reads the three settings and the file's loudness (a settings or metadata read that fails must never stop playback: fall back to the user volume, like `ResolveVolume` does) and is used everywhere `playerAudio.SetVolume` is called, including `ApplyVolume` and the call after `Load` in `StartCurrent`.
- [ ] **Step 4: Run** both classes. Expected: PASS.
- [ ] **Step 5:** `git add` new files.

### Task 5: Player contract, fade curve and the two-slot AudioPlayer

**Files:**
- Modify: `Presentation/Interfaces/Services/IAudioPlayer.cs`, `App/Platforms/Windows/AudioPlayer.cs`, `Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeAudioPlayer.cs`
- Create: `Presentation/Models/CrossfadeCurve.cs`
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/CrossfadeCurveTest.cs`

**Interfaces:**
- Produces on `IAudioPlayer`: `Task PreloadNext(string path, double volume)`; `Task ClearNext()`; `Task SetCrossfade(TimeSpan length)`; `event Action? Advanced`.
- Produces: `CrossfadeCurve.OutVolume(double progress): double` and `InVolume(double progress): double` (static, equal-power: `cos`/`sin` of `progress·π/2`, progress clamped to 0..1).
- Fake: `PreloadedPath: string?`, `Crossfade: TimeSpan`, `RaiseAdvanced()` (makes the preloaded path the loaded one and clears the preload), calls recorded in `CallList` as `PreloadNext <path>`, `ClearNext`, `SetCrossfade <seconds>`; `Load` and `Stop` clear `PreloadedPath`.

- [ ] **Step 1: Write failing tests** (`CrossfadeCurveTest`, tolerance compare): `OutVolume(0) = 1`, `OutVolume(1) = 0`, `InVolume(0) = 0`, `InVolume(1) = 1`, `OutVolume(0.5)² + InVolume(0.5)² ≈ 1` for several progress values, and progress outside 0..1 is clamped.
- [ ] **Step 2: Run** `-class "*CrossfadeCurve*"`. Expected: FAIL.
- [ ] **Step 3: Implement** `CrossfadeCurve`, the interface members with a one-line contract comment each, and the fake. Then `AudioPlayer`: a private nested type (or small file) for one slot holding `MediaPlayer`, `MediaSource` and its `Claim` state, so the existing guards apply per slot; `_current` and `_next` slots under `_lock`. `PreloadNext` opens the file paused with the given volume (volume 0 while crossfading) and disposes any earlier `_next`. A timer tick (the existing one-second timer is too coarse: use a short `PeriodicTimer` or `DispatcherTimer` of about 50 ms only while a fade is running) starts the next at `Duration − crossfade` and ramps both slots with `CrossfadeCurve` scaled by their target volumes; with crossfade 0 the swap happens on `MediaEnded` of the current slot. After the swap `_next` becomes `_current`, the old slot is disposed, `Advanced` is raised, and `Ended` is not. `Load`, `Stop`, `Seek` cancel a running fade; `Load` and `Stop` also dispose `_next`. `SetVolume` updates the current slot (and the preloaded one is only changed by the next `PreloadNext`). `Position`, `Duration`, `IsPlaying` read the current slot.
- [ ] **Step 4: Run** `-class "*CrossfadeCurve*"`, build the unit test project, then compile-check the App for Windows into a scratch folder. Expected: PASS and 0 errors. The two-player behaviour itself can only be checked by hand: list in the final report what to try (album with two songs gapless, crossfade 5 s, Next during a fade, delete/edit tags of the next song while it is preloaded).
- [ ] **Step 5:** `git add` new files.

### Task 6: PlayerService preloading and `Advanced`

**Files:**
- Modify: `Presentation/Services/PlayerService.cs`
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/PlayerServiceTest.cs`

**Interfaces:**
- Consumes: Task 4 `OutputVolume`, Task 5 `IAudioPlayer` members, `FindNext`/`FirstPlayable`, `PrepareFile`, `storeFile.GetPath(Guid)`.

- [ ] **Step 1: Write failing tests** (use `FakeAudioPlayer`, `FakeFileStore`; one `[Fact]` each, named as below):
  - `Play_PreloadsTheNextFileThatIsOnTheDevice` — after starting item 1 of two, `PreloadedPath` is item 2's path and the call carries item 2's output volume.
  - `Play_NextFileNotOnDevice_PreloadsNothing` — `PreloadedPath` is null and a later `RaiseEnded()` still plays item 2 through `Load` (today's path).
  - `Advanced_MovesTheQueueToThePreloadedItem_WithoutLoading` — after `RaiseAdvanced()` the queue's current is item 2, `CallList` has no second `Load`, and the file use and history are updated like `OnEnded`; item 3 is preloaded.
  - `Advanced_ItemAddedNextAfterPreload_AdvancesToThePreloadedOne` — queue edited to put another song next after the preload; the preload is redone (`ClearNext` then `PreloadNext`) before `RaiseAdvanced`, and in a variant where `RaiseAdvanced` fires first the queue advances to the song that was preloaded.
  - `QueueChanged_NextItemChanges_PreloadIsRedone`; `QueueChanged_NothingNext_PreloadIsCleared`.
  - `ReleaseForWrite_ForThePreloadedFile_ClearsThePreloadFirst` and afterwards it is preloaded again.
  - `RepeatOne_PreloadsTheSameFile`.
  - `Next_WhileFading_StopsTheFadeAndLoadsTheNextItem` (`Load` after `ClearNext`/no stale preload).
  - `Stop_ClearsThePreload`.
  - `CrossfadeSetting_IsPassedToThePlayer` — `SetCrossfade` receives the `CrossfadeSeconds` setting, again after the setting changes (`serviceSetting.Changed`).
- [ ] **Step 2: Run** `-class "*PlayerService*"`. Expected: FAIL.
- [ ] **Step 3: Implement:** a private `Preload()` called at the end of `StartCurrent` (after `Prefetch`), from the `serviceQueue.Changed` and `serviceSetting.Changed` handlers (through `Fire`), and after `Advanced`. It finds the next playable item with `FirstPlayable()` (and the repeat-one case), skips when its file is not on the device or `_failedSet` has it, runs `PrepareFile` for it first, and remembers `_preloadedItemID` under `_lock`; when the remembered ID equals the new next it does nothing, otherwise `ClearNext` then `PreloadNext`. `ReleaseForWrite` and `StopPlayback` clear the preload and the remembered ID. A new `playerAudio.Advanced` handler (through `Fire`) is guarded by the version like `OnEnded` and advances the queue with `QueueEditEnum.Advance` and the item that was preloaded, not whatever `FindNext` says now. `SetCrossfade` is sent after `Load` and when the setting changes.
- [ ] **Step 4: Run** `-class "*PlayerService*"` then the whole unit suite. Expected: PASS.
- [ ] **Step 5:** `git add` new files.

### Task 7: Whole-feature verification

- [ ] **Step 1:** Run the whole unit suite and the integration test project. Expected: all pass.
- [ ] **Step 2:** Compile-check the Windows App into a scratch folder, and build the API. Expected: 0 errors, no new warnings.
- [ ] **Step 3:** Report what could not be run and what to check by hand: ffmpeg installed on the API host and an upload gets a loudness; two songs of one album play without a gap; crossfade of 5 s; Next/Previous/seek during a fade; editing tags of the next queued song; changing the three settings while playing.
