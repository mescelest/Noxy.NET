# Handoff — Android client (2026-12-05)

Spec: `docs/specs/mediaplayer/2026-12-05-android-client-design.md`. Plan: `docs/temp/plans/2026-12-05-android-client.md`. Ledger (git-ignored, full detail and rulings): `docs/temp/ledger-android.md`.
Nothing is committed (CLAUDE.md / memory: never commit; new files are `git add`ed). The working tree also holds the user's own uncommitted edit to `SettingCatalog.cs`, which causes the 3 known unit-test failures below.

## Where it stands

The phone app works end to end on the user's OnePlus 15: Google sign-in, library (songs, albums, artists, genres, playlists), download, upload, playback with the screen locked, notification and lock-screen controls, queue page, full player with seek bar, settings (playback + device name), and remote sessions in both directions (the user controlled the desktop from the phone).

User direction: **function first, design later.** The user will go through the app and design it themself. Do not polish looks unless asked.

### Projects
- `Noxy.NET.MediaPlayer.Maui` (android + windows): shared MAUI contract implementations, `AddMauiServices()`, `MauiTexts.resx`.
- `Noxy.NET.MediaPlayer.WindowsApp` (renamed from `.App`): Windows only.
- `Noxy.NET.MediaPlayer.AndroidApp`: the phone UI (`AndroidTexts.resx`), `Platforms/Android/Services/{AudioPlayer, MediaKeyService, PlaybackService}`, `Services/{GoogleSignInService, MediaSessionBridge, PlaybackDisplayReader, AppCloser}`. Min SDK 26.
- Shared logic changed in `Presentation` (affects Windows too): `PlaybackDisplay.Of` takes `mediaFileIDOfItem` (remote seek bar duration was always 0: the remote state names a queue item, not a song); `IQueueService.MediaFileIDOfItem` extension; `PlaybackReporterService.QueueClaim` pauses a controller whose claim got no answer or failed.
- Windows: the "Playing on X"/Offline text was removed from `MediaTrackInfo` (the bar shows art, title, artist only).

## Verified on the device
Google sign-in and session kept across restart; playback, foreground service, media session, notification buttons (touch), notification permission prompt, audio focus loss to another app, crossfade audible (~10 s, matches the setting); library tabs, album/artist/genre/playlist pages, queue ("seem to be working", the user); controlling the desktop from the phone.

## Built but NOT verified on a device
- Settings page (toggle/number settings, device name saved and kept after restart?).
- Full player seek bar on the phone, and the seek bar of a *controlling* device after the duration fix.
- Network change while controlling (the reporter fix is unit-tested RED→GREEN but the user's exact failure was never reproduced; no logs).
- Swipe-away release (`AppCloser`): the desktop should show the song paused with the phone's position, and play on the desktop should carry on from it. Only runs while `PlaybackService` is alive; back-button exit deliberately keeps playing.
- Desktop controlling the phone (transfer to the phone via the desktop's picker), device name shown in the desktop list.
- Never tested: email+password sign-in (user's account is Google-only), sign-out round trip, long lock / Doze / OEM battery killer, gapless at crossfade 0.

## Known gaps / next steps (rough order)
1. Run the unverified list above; fix what fails.
2. Phone actions that have no buttons yet: add to queue, play next, add to playlist; create/edit/delete playlists; song detail page; a search over artists/albums (Windows has a global Search page; the phone only has library-song search).
3. Settings still missing: LoudnessTarget, UnmuteVolume, export patterns, lyrics, search, theme, server picker, a storage screen (space used, remove all downloads).
4. The user finds what happens behind the scenes (download/sync/upload status) confusing — a UX pass for it.
5. Invite-code dialog for Google/email sign-up on the phone (in the plan's "Later").
6. Later per the spec: lyrics, invites, admin, organiser, signed release build.
7. Hygiene: `app.css` in AndroidApp is a copy of the Windows one (drift risk); song list is not virtualised; Library bottom-nav item is only active on `/` (not on `/albums` etc.); settings save logic exists twice (Windows `SettingList` and the phone's `SettingToggle`/`SettingNumber`).
8. Finish: add a "Built" section to the spec, delete the plan and the ledger, run a final review (`/code-review`), then the user decides about committing.

## How to build, install and test
- Android builds only work with SDK 10 from a scratch folder holding a `global.json` (`{"sdk":{"version":"10.0.404","rollForward":"disable"}}`); do not add one to the repo. Install on the phone: `dotnet build <abs path>/Noxy.NET.MediaPlayer.AndroidApp.csproj -t:Install` from that folder. Same folder for compile-checking the Windows app with `-p:OutDir=<scratch>/appout/`.
- Unit tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"`. Baseline: 4439 total, **3 failed** (`HandlerSettingListTest` ×3, from the user's `SettingCatalog.cs` edit).
- Device: `/c/Android/sdk/platform-tools/adb.exe`, serial 3B15AS01HSM00000, app `com.noxy.net.mediaplayer/crc64e5721505c7bae59c.MainActivity`. Before tapping with `adb input`, check `dumpsys activity activities | grep topResumedActivity` — a blind tap once hit the user's browser. The phone locks quickly; "Stay awake while charging" helps. `adb input keyevent KEYCODE_MEDIA_*` drives the media session.
- Razor/CSS can only be compile-checked; the look is for the user to judge.
- UI texts go through `AndroidTexts.resx`; the designer is regenerated by `gentexts.pl` in the session scratchpad (gone after a reboot — edit the resx and designer by hand then). Google Android OAuth client needs "Enable custom URI scheme" (done).
- Project rules to keep: one class per file, lowercase kebab-case CSS, `::deep >` chains starting at your own element (skill `blazor-scoped-css`), no inline logic in markup, pages only compose components, no outer margin on component roots, "song" wording, no `Async` suffix without a sync twin.
