# Handoff: design of the Android phone client (2026-12-07)

## Next

Design the phone app. The features are in; the screens were built "function first, design later" and have had no design pass.

Not decided yet: whether the user leads screen by screen or Claude proposes mockups first (asked twice, not answered). Proposed start: agree which screens exist and what each one has to show, then mock up. The full player and the song list are seen most.

## What the design has to cover

- **Download and sync feedback** (the user: part of the full design, not added piecemeal). Today "Download all songs" shows nothing while it works: no progress, no failures, no "not enough space". The data exists in `FeatureDownloadState.Progress`; per-song state is only the icon on the row.
- Dragging the seek bar before the first play snaps back (no file is loaded yet). Offered to make the drag set the start point; not decided.

## Screens

`Noxy.NET.MediaPlayer.AndroidApp`, `Pages/` composing `Components/`:

- Sign-in: Google sign-in, invite code, server field and saved servers (server picker is only before signing in).
- Library: songs, artists, albums, genres, playlists (each with its own page), search, upload, long-press song menu, song details.
- Player: mini player, full player, queue, lyrics, devices and other sessions, join prompt.
- Settings: playback, this device, storage, theme, links to invites and administration, sign out.
- Invites; Administration (users, roles, server).

Not on the phone, by decision: the organiser, lyrics overview and lyrics editor.

## Where to read

- `docs/UI-GUIDE.md`, skill `blazor-scoped-css`.
- History and testing: `HANDOFF-2026-12-06-android-client.md` (and 12-05 before it).

## Build and device

- Build with SDK 10: run from a scratch folder holding `global.json` `{"sdk":{"version":"10.0.404","rollForward":"disable"}}`:
  `dotnet build "<repo>/Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/Noxy.NET.MediaPlayer.AndroidApp.csproj" -t:Install`
- adb: `C:/Android/sdk/platform-tools/adb.exe`. With no device connected, `logcat` waits forever; check `adb devices` first.
- The screens can be inspected without touching the phone: `adb forward tcp:9333 localabstract:webview_devtools_remote_<pid>`, then the DevTools protocol (`Blazor.navigateTo`, read `innerText`).
- Before any `adb input` tap, check the app is on top (`dumpsys activity activities | grep topResumedActivity`).
- App `ILogger` output does not reach logcat.
- Unit tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest` (4484 pass).

## State

Everything tested by the user on 2026-12-07 works, including moving playback between phone and PC. The user was committing; check `git status`.

Unexplained: 11 downloads once failed with "The download was interrupted" shortly after app start; later attempts all succeeded.
