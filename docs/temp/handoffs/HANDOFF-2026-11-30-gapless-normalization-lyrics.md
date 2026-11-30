# Handoff 2026-11-30: gapless, crossfade, normalization done; lyrics next

## Where things stand

Gapless playback, crossfade and volume normalization are implemented and unit/integration tested, but **never run for real**: ffmpeg was not installed when the code was written (the user has installed it since), and the two-player `AudioPlayer` cannot be driven from the CLI. Nothing is committed (project rule: never commit, `git add` new files only). The working tree also holds the user's own unrelated uncommitted work.

Docs:
- Spec: `docs/specs/mediaplayer/2026-11-30-gapless-crossfade-normalization-design.md`
- Plan (all 7 tasks done): `docs/temp/plans/2026-11-30-gapless-crossfade-normalization.md`
- Ledger with rulings (git-ignored): `docs/temp/ledger-gapless.md`

## What was built

- **Settings** (per user, read by the playing device): `NormalizeVolume` (bool, on), `LoudnessTarget` (int LUFS, -23..-10, default -18), `CrossfadeSeconds` (0..12, default 0 = gapless). `SettingKey`/`SettingCatalog`, `ISettingService` getters, settings page texts in `AppTexts.resx`.
- **Loudness on the server:** `EntityMediaFile.LoudnessLufs` (nullable), in the user's regenerated `Initial` migration (the separate AddLoudnessLufs migration is gone). `ConfigLoudness` (`Loudness` section in appsettings: `FfmpegPath`, `TimeoutSeconds`), `LoudnessMeasurementService` (ffmpeg `ebur128`, args via `ArgumentList`), `LoudnessReport.Parse`, hooked into `UploadProcessor` (a failure stores null and never fails the upload).
- **Client gain:** `PlaybackGain` (Presentation/Models) and `PlayerService.OutputVolume`; the user's own volume (stored, shown, reported to other devices) is never the gain-adjusted one.
- **Player:** `IAudioPlayer` gained `PreloadNext`, `ClearNext`, `SetCrossfade`, `Advanced`. `AudioPlayer` (Windows) has two slots with `_fadeLock`, a generation counter, and a 50 ms fade timer using `CrossfadeCurve` (equal power). `PlayerService` "Opening the next file ahead" region: `Preload`, `ClearPreload`, `ForgetPreload`, `OnAdvanced`. `IFileUseService.UseNext` keeps tag writes away from the preloaded file; `ReleaseForWrite`/`ReloadAfterWrite` have an "open ahead" branch (the reload is fire-and-forget to avoid a lock cycle with the tag service's gate).
- **Settings UI:** the loudness target is a 13-step slider (`InputElementRange`, saved on commit) with no number shown. The Account card (`SectionAccount`) is one grid: second column up to `--size-setting-value` (12.5rem, new variable added with the user's approval), email ellipsised, hint texts get the rest. `SettingList` rows use `subgrid`.
- **Crash fix:** `WindowStateKeeper.GetWorkAreaList` crashed at launch (`InvalidCastException` enumerating the WinRT display list). Now read by index, and `InvalidCastException` added to the catch. The user confirmed the app starts; unconfirmed whether the saved window position is actually restored (log line "The window could not be put back where it was" would mean the fallback is firing).

## Rulings and known limits

- No preload across a repeat wrap (preloading would mutate the queue early): one gap per repeat pass.
- Preload runs in the background (`Fire`) so starting a song never waits on preparing the next one.
- No backfill: existing songs have null loudness and play unnormalized until re-uploaded or the data is reset.
- Deferred minors from the review: a next song shorter than the crossfade loses its end event; a volume change during a fade only reaches the outgoing song; toggling normalize/target does not change the current song until the next track; a tag write on the next song cuts an audible crossfade; a preload the player dropped silently is not retried.
- Known failing test, unrelated and pre-existing: `DeviceResetServiceTest.ResetPreferences_RemovesEveryTableLayoutKey_AndRestoresTheDefaults` (compares table layouts).
- The real-ffmpeg unit test `LoudnessMeasurementServiceTest.Measure_ASineWave_ReturnsALoudness_WhenFfmpegIsInstalled` skips when ffmpeg is not on the test process's PATH; it should now run once the tools are restarted.

## To check by hand (nothing below has been seen working)

1. Upload a new song with ffmpeg installed; `LoudnessLufs` is not null. (Apply the regenerated migration to the database first, if not done.)
2. Two songs of one album play without a gap.
3. Set the fade to 5 s; let a song end on its own. Press Next/Previous/seek during a fade; pause and resume mid-fade.
4. Edit the tags of the song queued next while the current one plays (needs "Update file metadata" on).
5. Change the three settings while playing.
6. Settings page: slider width and right-edge alignment, a long email cutting off cleanly, the offline notice spanning the card, behaviour in a narrow window.
7. Close and reopen the app: window comes back where it was.

## Next: lyrics

The user wants lyrics next, with **a page and a button that work much like the queue in the player bar**. Not started: nothing designed or recon'd yet beyond that sentence. Start with the superpowers brainstorming skill (project rules: specs in `docs/specs/mediaplayer/`, plans in `docs/temp/plans/`). Things worth looking at first: how the queue button/page (`Pages/Queue.razor`, the player bar) are built, where tags are read (`MediaTagReadingService`, TagLib supports embedded lyrics, USLT/SYLT), whether to also support `.lrc` files for timed lines (the earlier suggestion), and how lyrics would reach the client (a field on the media file response vs a separate fetch).

After lyrics, the user's rough priorities from earlier: queue handoff ("play here") medium, global search later, sleep timer / resume position / M3U export low, smart playlists far off. Already present: duplicate detection (content hash), per-device volume, Windows media keys/overlay, bulk tag editing (the organiser).

## Project rules to keep following

Never commit, `git add` new files. Pre-production: no compatibility fallbacks or backfill. One class per file by default. Tunable behaviour becomes a user setting. Ask before adding a CSS variable. Reuse existing UI controls. Mediaplayer UI says "song". Component CSS may not hold size literals (`StyleRuleTest`). Run unit tests with `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"`; build the App into a scratch folder.
