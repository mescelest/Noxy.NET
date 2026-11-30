# Gapless playback, crossfade and volume normalization — design

Status: awaiting approval. Scope: Windows client and the API. Android has no player yet and is not touched.

## Intent

Songs should follow each other without a gap, as on an album, with an optional crossfade, and every song should play at about the same loudness. Today every track change is a stop, a load and a play, which leaves an audible gap, and nothing evens out loudness
between files.

Library files carry no ReplayGain tags, so loudness has to be measured.

## Goals

- Gapless transition at the end of a song when the next one is known and on the device.
- A crossfade length setting (seconds). 0 means gapless.
- A "normalize volume" setting. Each file's measured loudness is turned into a gain that is applied on the playing device.
- Loudness is measured once, on the server, when a file is uploaded.

## Non-goals

- Android (no player exists).
- Backfilling files that are already uploaded. They play at unity gain until re-uploaded (pre-production: no backfill).
- Reading ReplayGain tags, album gain, or track-versus-album gain modes.
- Crossfade for a skip: Next, Previous, picking a song and seeking cut immediately.
- Sample-accurate gapless for formats whose encoder padding Windows does not trim. Whatever Media Foundation delivers is accepted.

## Anti-goals

- A track change that is slower than today when the next file is not ready. It must fall back to the current stop/load/play.
- An upload that fails because loudness could not be measured.

## Constraints

- `IAudioPlayer` is the only contract that knows a sound device. Platform code stays in the App.
- Tags are written before a file plays (`PrepareFile`), and the file handle must be released on request (`ReleaseForWrite`), so a file opened ahead of time must be droppable.
- Per the project rules: one class per file, logical classes rather than helpers, no compatibility fallbacks, new CSS variables need asking first (none are expected), the user-facing text lives in the resx files.

## Approaches considered

1. **Two player instances with a preloaded next song (chosen).** `AudioPlayer` holds a current and a next `MediaPlayer`. Gapless is the swap, crossfade is a volume ramp across the two. Most work, but gapless and crossfade come from one mechanism and the
   contract stays portable.
2. **`MediaPlaybackList`.** Gapless for free, but no crossfade, and it wants a fixed list while the queue changes constantly and can be driven remotely.
3. **Own decoder and mixer.** Full control, but a large new component and Android would need its own anyway.

Loudness measurement:

1. **ffmpeg `ebur128` on the server at upload (chosen).** All accepted formats, one result for every device. Adds ffmpeg as a server dependency.
2. Client-side scan with NAudio. No server dependency, but the first play of every file is unnormalized, and it is Windows-only.
3. Managed decoder libraries. One per format, patchy for m4a/opus/flac.

## Design

### Loudness (server)

- A new nullable `LoudnessLufs` (double) on the media file entity and table, returned in `ResponseMediaFile`. It is a property of the audio, not a tag, so it does not belong with the editable metadata. One migration.
- A logical class, `LoudnessMeasurement`, runs ffmpeg (`-nostats -i <file> -af ebur128=peak=none -f null -`) and parses the integrated loudness from the summary. The ffmpeg path is a configuration option (default `ffmpeg`, found on the path).
- `UploadProcessor` measures after the file is validated and before it is stored. If ffmpeg is missing, fails, or times out (configurable, default 60 s), `LoudnessLufs` stays null and a warning without a path is logged. The upload still succeeds.
- Unit tests parse recorded ffmpeg output. Running ffmpeg itself is covered by one test that is skipped when ffmpeg is not installed.

### Settings

- Three settings are added to `SettingCatalog`, `SettingKey` and the settings page. They are per-user settings like the existing ones, and are read by the playing device:
    - `NormalizeVolume` (bool, default on).
    - `LoudnessTarget` (integer LUFS, −23 to −10, default −18), so the user can pick how loud normalized playback is.
    - `CrossfadeSeconds` (integer 0–12, default 0).
- Anything else this design hard-codes that a user could reasonably want to tune should be a setting too, not a constant. Those that are left as constants (the crossfade curve) are listed under "left to the builder".

### Gain (client)

- A logical class, `PlaybackGain`, turns `(loudnessLufs, userVolume, normalize)` into the volume the player is given: gain dB = target − loudness, with the target from the `LoudnessTarget` setting (default −18 LUFS, the ReplayGain 2 reference). The result is
  `userVolume × 10^(gain/20)` clamped to 1.0. Null loudness or normalization off gives unity.
- `ResolveVolume` in `PlayerService` is the one place that applies it. The user's own volume setting and the remote volume reported to other devices remain the user's volume, not the gain-adjusted one.

### Player contract

`IAudioPlayer` gains:

- `Task PreloadNext(string path, double volume)` — opens the file paused at zero. Replaces any earlier preload. `ClearNext()` drops it (releases the handle).
- `Task SetCrossfade(TimeSpan length)` — 0 means gapless.
- `event Action? Advanced` — the player moved to the preloaded file by itself. `Ended` is raised only when nothing was preloaded, as today.

`AudioPlayer` (Windows):

- Two `MediaPlayer` slots. At the end of the current one (or `duration − crossfade` when a crossfade is set) the next starts and becomes current. During a crossfade both play and the volumes follow an equal-power curve. The old one is disposed after the fade,
  or at once for gapless.
- The existing guards (`Claim`, stale-player checks, pending seek) are kept per slot. `Load`, `Stop`, `Seek` and the other calls act on the current slot and cancel any fade in progress. A `Load` or `Stop` also clears the preload.
- `Position`, `Duration` and `IsPlaying` always describe the current slot.

### PlayerService

- After a file starts playing, and whenever the queue changes, `PlayerService` works out the next playable item (the existing `FindNext`) and, if its file is on the device and prepared, calls `PreloadNext`. If it is not on the device it does nothing, and the
  transition falls back to today's path.
- The preloaded file is prepared (tags written) before the preload, as a file is today before it plays. If a tag write needs that file, `ReleaseForWrite` calls `ClearNext()` first and the preload is redone afterwards.
- On `Advanced` the queue is advanced to the preloaded item without a load, the current file use and history are updated as in `OnEnded`, and the next preload is arranged. On `Ended` nothing changes.
- Repeat-one preloads the same file again. At the end of the queue nothing is preloaded.
- Next, Previous, picking a song, and seeking cancel any fade and cut, as in non-goals.

### What is left to the builder

- Exact crossfade curve constants, and how long the preload waits for the file to open before the transition is allowed to fall back.
- Where the ffmpeg timeout and path options live, following the existing configuration classes.
- Test layout, following the existing player tests (a fake `IAudioPlayer` extended with the new members).

## Calls I made (to check)

- Target loudness −18 LUFS, and a clamp at full volume rather than a limiter.
- A loudness failure never fails an upload.
- Crossfade is skipped for manual skips.
- Existing files are not scanned.
- Setting defaults: normalize on, crossfade 0.
