# Android Client Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A separate Android Blazor UI on logic shared with the Windows app. First version: sign in, upload, download, play music. Then remote sessions in both directions. Debug sideload builds only.

**Architecture:** New `Noxy.NET.MediaPlayer.Maui` library holds the MAUI-based contract implementations that work on both platforms. `WindowsApp` becomes Windows-only. New `Noxy.NET.MediaPlayer.AndroidApp` holds the phone UI and Android platform services. Fluxor state and `PlayerService` stay in `Presentation`.

**Tech Stack:** .NET MAUI Blazor Hybrid, Fluxor, `Noxy.NET.UI.Shared`, xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-12-05-android-client-design.md`. Remote playback behaviour: `docs/specs/mediaplayer/2026-11-16-remote-playback-design.md`.

## Global Constraints

- Project rules: never commit (new files get `git add`); one class per file; CSS classes lowercase kebab-case; before any `*.razor.css` invoke `blazor-scoped-css`; no inline logic in Razor markup; pages only compose components; no outer margin on a component root; `[EditorRequired]` only; no `Async` suffix without a sync twin; "song" wording in UI text; no new CSS variable without asking; no fallbacks or compat shims (pre-production).
- No MAUI, Blazor or Android type in `Presentation`.
- Windows behaviour must not change in phase 1: build the App and run the existing tests before and after. See memory `reference_running-tests-and-app-build` for how (`dotnet run -- -class`, App builds into a scratch folder with SDK 10).
- The user installs the MAUI workload and Android SDK (machine-level; give the command, do not run it). Phases 2 onwards need it.
- Google sign-in on Android needs a new OAuth client (package name plus debug keystore SHA-1) created by the user; its ID goes into `Google:ClientIdList`.

## Review Focus

- Phase 1 moves files only; no behaviour change, Windows still starts and signs in.
- Nothing in `AndroidApp` duplicates a Fluxor feature, reducer or service from `Presentation`.
- Android components use their own namespace and do not reuse Windows component names.
- Playback keeps going with the screen off (foreground service, notification).

---

## Phase 1: Extract shared MAUI code

- [ ] **1.1 Inventory.** Read each file in `WindowsApp/Stores`, `WindowsApp/Services`, `WindowsApp/Models`, `WindowsApp/Enums`. For each, mark: cross-platform (uses only MAUI Essentials or plain .NET), Windows-only, or UI-bound. Write the result into the ledger `docs/temp/ledger-android.md` (git-ignored).
- [ ] **1.1b Rename** the project `Noxy.NET.MediaPlayer.App` to `Noxy.NET.MediaPlayer.WindowsApp` (folder, csproj, solution entry, namespaces, test references, publish scripts), as its own step so the diff stays reviewable. Build and test before going on.
- [ ] **1.2 Create `Noxy.NET.MediaPlayer.Maui`** (`net10.0-android;net10.0-windows10.0.19041.0`, references `Presentation`, `Storage`, MAUI Controls). Add to the solution. `git add` the new files.
- [ ] **1.3 Move** the cross-platform files (likely `SecureSessionStorage`, `PreferencesServerAddressStorage`, `PreferencesDevicePreferenceStorage`, `ClipboardService`, `FileSaver`, pickers, `ToastExportProgress`; confirm in 1.1). Add `AddMauiServices()` in `Maui` that registers them. Models and enums with no Blazor types go to `Presentation`. Fix namespaces and usings (including tests).
- [ ] **1.4 Make `WindowsApp` Windows-only.** `App.csproj` target `net10.0-windows10.0.19041.0` only; remove `Platforms/Android`, the Android conditions, and `UnavailableGoogleSignInService`. `MauiProgram` calls `AddMauiServices()` and keeps the Windows-only registrations.
- [ ] **1.5 Verify.** Build the App (scratch folder, SDK 10), run the unit tests, start the app and sign in. Report output faithfully.

## Phase 2: Android shell

- [ ] **2.1** Create `Noxy.NET.MediaPlayer.AndroidApp` (`net10.0-android`, min SDK 24, debug sideload only), referencing `Presentation`, `Storage`, `Maui`, `Noxy.NET.UI.Shared`, `Shared.Fluxor`. Add to the solution.
- [ ] **2.2** `MauiProgram`: register Fluxor, `AddPresentation…` extensions as `WindowsApp` does (copy the wiring, not the state), `AddMauiServices()`, and an `IGoogleSignInService` placeholder that reports unavailable until 2.4. Read `WindowsApp/MauiProgram.cs` for the exact order.
- [ ] **2.3** Phone layout: `Routes`, main layout with bottom navigation and a mini-player slot; pages for server address, login and an empty library. Invoke `blazor-scoped-css` before the CSS. Ask before adding CSS variables.
- [ ] **2.4** Google sign-in spike on a real device: system browser with PKCE and a custom-scheme redirect (intent filter in the manifest). User creates the Android OAuth client; add its ID to `Google:ClientIdList` in the API settings. Keep the placeholder if the spike fails and report why.
- [ ] **2.5** Verify: install the debug build by sideload, enter the server address, sign in with email and password (and Google if 2.4 worked), see the empty library.

## Phase 3: Playback, library, upload, download

- [ ] **3.1 Read** the Windows `AudioPlayer` and `IAudioPlayer` to list what the contract needs (seek, volume, events, gapless, crossfade, normalisation). Choose the Android engine (platform `MediaPlayer`, ExoPlayer binding or MediaElement) and record the reason in the spec's design section.
- [ ] **3.2** Implement `IAudioPlayer` for Android with a foreground service, media session, notification and lock-screen controls. Unit-test whatever logic is not the engine itself.
- [ ] **3.3** Library screens: songs, albums, artists, genres, playlists, search, queue. Mini-player and full-screen player.
- [ ] **3.4** Download: stream a file to device storage via the shared `IDownloadService`, show progress, play offline.
- [ ] **3.5** Upload: audio picker via the Android storage access framework, upload through the shared flow.
- [ ] **3.6** Settings and storage screens needed by the above.
- [ ] **3.7** Verify on device: upload a file, download another, play with the screen off, kill and restart the app and keep the session.

## Phase 4: Remote sessions (both directions)

- [ ] **4.1 Read** the remote playback spec and the session code in `Presentation`. Note anything the phone UI must add (device list, "playing on X" state, remote controls).
- [ ] **4.2** Phone UI: device picker, remote transport controls in the mini and full player.
- [ ] **4.3** Verify both directions on real devices: start on the desktop and control from the phone; start on the phone and control from the desktop. Fix what differs, in `Presentation` where the cause is shared.

## Later (own spec and plan each, in this order)

Invite codes on the sign-in screen (Google invite dialog, email sign-up), user-requested 2026-12-05 for "some point".

Lyrics, invites, admin, organiser (with the lyrics editor). Signed release build for the Play Store.

## Finish

- [ ] Add a "Built" section to the spec; delete this plan and `docs/temp/ledger-android.md`.
