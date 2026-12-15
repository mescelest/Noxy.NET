# Android client: a separate Blazor UI on shared logic

## Intent

The user wants to listen to their library on a phone. The Windows UI is built for a wide screen, a mouse, hover and hotkeys; squeezing it into a phone layout would be harder than building phone components. So Android gets **its own Blazor UI**, while the logic
underneath exists once.

## Goals

- A new `Noxy.NET.MediaPlayer.AndroidApp` MAUI Blazor Hybrid app (`net10.0-android` only) with its own layout, pages and components designed for touch and a small screen.
- The state and logic are shared and not copied: the Fluxor features, services and contracts already live in `Noxy.NET.MediaPlayer.Presentation`, and the disk implementations in `Storage`.
- `Noxy.NET.MediaPlayer.WindowsApp` becomes Windows-only.
- Android plays the library offline (files on device, same sync and download as Windows), signs in with Google, and keeps the session in secure storage.

## Non-goals

- Making the Windows UI responsive.
- Android-only features beyond playback basics (widgets, Android Auto, Wear) in the first version, and lyrics, invites, admin and organiser until after remote sessions.
- Any change to the API, other than what sign-in needs (see below).

## Anti-goals

- State, reducers or services copied into the Android project so the two drift apart.
- Platform types leaking into `Presentation` (existing rule).
- Android components that reuse Windows component names with different behaviour, which makes search results and reviews confusing. Android components live in their own project and namespace.

## Constraints

- Project rules in `CLAUDE.md` and memory apply: one class per file, lowercase kebab-case CSS, no inline logic in markup, pages only compose components, `EditorRequired`, "song" wording in UI text, no commits.
- Pre-production: no fallbacks or compatibility shims for the old `WindowsApp` layout.
- The machine needs the Android workload and SDK; the user installs it (machine-level command, given in the plan).

## Approaches considered

- **A. Fully separate Android project, own state.** Cleanest split, but state and flows are written twice and drift.
- **B. Shared project plus two UI shells (chosen by the user).** Shared code is extracted once; each platform has its own look.
- **C. One `WindowsApp` project, per-platform component folders.** Least work now, but both UIs stay tangled in one csproj, which is what the user wants to avoid.

## Design

### Current state (found while scoping)

- The Fluxor features (`Download`, `Library`, `Player`, `Session`, `Search`, `Shell`, `TableColumns` and more) and `PlayerService` are already in `Presentation`, free of platform code. Only the UI-facing models (`MediaFileTableRow` and similar) and enums
  (`ThemeEnum`, `LoginSourceEnum`) are in `WindowsApp`.
- `WindowsApp` holds the MAUI-based implementations of `Presentation` contracts: `SecureSessionStorage`, `PreferencesServerAddressStorage`, `PreferencesDevicePreferenceStorage`, the pickers, `FileSaver`, `ClipboardService`, `ToastExportProgress`. Most of these
  use MAUI Essentials and should work on Android as written.
- Windows-only today: `AudioPlayer`, `GoogleSignInService`, `MediaKeyService`, `WindowStateKeeper`, `FolderOpener`. On Android `IGoogleSignInService` is bound to `UnavailableGoogleSignInService` and there is no `IAudioPlayer`.
- `Platforms/Android` exists in `WindowsApp` (manifest, `MainActivity`, `MainApplication`) but was never built out.

### Parts

1. **`Noxy.NET.MediaPlayer.Maui`** (new class library, `net10.0-android;net10.0-windows10.0.19041.0`): the MAUI-based contract implementations that work on both platforms, moved out of `WindowsApp`, plus an `AddMauiServices()` extension that registers them.
   The builder checks each file in `WindowsApp/Stores` and `WindowsApp/Services`: truly cross-platform ones move; Windows-only ones stay in `WindowsApp`.
2. **UI-facing models and enums** used by both UIs move to `Presentation` if they have no platform or Blazor types; otherwise to `Maui`. *(my call)*
3. **`WindowsApp`** keeps the Windows UI and Windows-only services; its Android target, `Platforms/Android` and the Android conditions in `MauiProgram` are removed. Windows behaviour must not change.
4. **`Noxy.NET.MediaPlayer.AndroidApp`** (new): `MauiProgram`, `Routes`, layout (bottom navigation, mini-player that expands to a full player), pages and components. Reuses `Noxy.NET.UI.Shared` components where they fit a phone; otherwise builds its own.
5. **Android platform services**, implemented in the Android project:
    - `IAudioPlayer` over the platform media session, with a foreground service, media notification and lock-screen controls so playback continues with the screen off.
    - `IGoogleSignInService`: system browser with PKCE and a custom-scheme redirect, as in the frontend MAUI spec. *(needs a short spike on a real device)*
    - `IFolderOpener`, file save and pickers via the Android storage access framework.
6. **Backend**: add the Android OAuth client ID to `Google:ClientIdList`. No code change expected.

### Audio engine (decided while building phase 3, 2026-12-05)

The contract (`IAudioPlayer`) is two files at a time (the loaded one and a preloaded one), volume, seek, position and the events `Changed`, `Ended`, `Advanced`, `Failed`. The Windows player keeps two independent players and runs the crossfade itself with a
timer on their volumes, so gapless and crossfade work the same way whatever the engine. Normalisation arrives as the volume.

- **Engine:** the platform `Android.Media.MediaPlayer`, two instances, the same loaded-plus-preloaded design as the Windows player. A file is awaited until prepared before it counts as loaded, so duration and seek work at once and there is no pending-seek
  state. *(my call)*
- **Why not ExoPlayer or MediaElement:** a binding adds packages and a second model (a playlist player) for something the contract already does with two players; MediaElement cannot hold two files for a crossfade. Cost if wrong: swap the class behind
  `IAudioPlayer`, nothing else changes.
- **System controls:** a platform `MediaSession` (lock screen, headset and notification buttons) is the Android `IMediaKeyService`; a foreground service of type `mediaPlayback` shows the media notification and keeps playback going with the screen off.
  `MediaKeyState` (playing, title, artist) feeds both.

### Delivery order (decided by the user)

1. **First version:** sign-in and server address, then upload, download and play music (library browsing, search, queue, mini and full player, and the settings and storage screens these need).
2. **Remote sessions:** start playing on the desktop and control it from the phone, and the other way round. The behaviour is already designed in `2026-11-16-remote-playback-design.md` and runs through `Presentation`, so if it works one way the other direction
   should need little extra. The plan verifies both directions on real devices.
3. **Then, in this order:** lyrics, invites, admin, organiser (with the lyrics editor).

### Phases

1. **Extract**: create `Maui`, move the shared implementations, make `WindowsApp` Windows-only. Windows builds and tests pass as before.
2. **Android shell**: new project that starts, shows the shell and navigation, and signs in against the server.
3. **Playback and library**: audio player, background service, notification, library screens, upload and download.
4. **Remote sessions**, both directions.
5. **Later screens** in the order above, each with its own spec and plan.

### Build target

Debug sideload builds only for now. A signed release build for the Play Store is the eventual goal and gets its own work later (keystore, release SHA-1 on the OAuth client, store listing).

## Left to the builder

- Which `WindowsApp/Stores` and `WindowsApp/Services` files are cross-platform (check each).
- Exact layout and component breakdown of each phone screen.
- Min Android version (the current manifest says 24).
- The playback engine choice (platform `MediaPlayer`, ExoPlayer binding or the MAUI MediaElement), decided after reading what the Windows `AudioPlayer` needs for gapless, crossfade and normalisation.

## Built

The Android app exists (`AndroidApp`, shared code in `Maui`). Later phone work has its own specs.

**Open.**

- Invite code dialog for sign-up on the phone (email and Google): wanted, not done.
- Never confirmed on a device: crossfade and gapless by ear, audio focus (a call, another app), notification buttons by touch, the notification permission prompt, behaviour after a long lock, and the two-device playback of phase 4.
- The feedback about downloading, syncing and uploading is confusing: a later UX pass.
- Settings still missing on the phone: loudness target, unmute volume, export patterns, lyrics, search, theme, server picker, storage.
