# Noxy.NET.Shared.Windows

Date: 2026-12-09. Status: built. Depends on the rename in `2026-12-09-shared-rename-design.md`.

## Intent

Windows apps in this repo need Windows-only code that no cross-platform library can hold. The first piece is `WindowStateKeeper`, which exists only in the media player's Windows host. LewdFilter will be a second Windows app and needs the same behaviour, so the
code moves to a shared library that both reference instead of being copied.

## Goals

- A new project `Noxy.NET.Shared.Windows`, targeting `net10.0-windows10.0.19041.0` (the same target as the Windows hosts), at the repo root next to `Noxy.NET.Shared`.
- `WindowStateKeeper` moves into it: it remembers the window's position, size and maximised state, and puts them back at the next start, fitted to the monitors that are connected now.
- The media player's Windows host uses the shared version, and behaves the same as before.
- LewdFilter's Windows host uses it too.

## Non-goals

- No other Windows code moves in this work (media keys, audio, Google sign-in stay in the media player). File dialogs and the folder opener are cross-platform MAUI services today (`MediaPlayer.Maui/Services`); whether LewdFilter reuses or re-creates them is
  decided in the LewdFilter spec.
- No change to `Noxy.NET.Shared.UI` or `Noxy.NET.Shared.UI.Fluxor`; they stay plain `net10.0`, since entity-management apps use them.

## What `WindowStateKeeper` depends on

- Windows only: WinUI `AppWindow` and `Window`, `Windows.Graphics`, `user32.dll` (monitor DPI), the DispatcherQueue.
- Media-player types in `MediaPlayer.Presentation`: `IDevicePreferenceStorage` (get/set/remove a string by key), `PresentationConstants.WindowPlacementKey` and `WindowMinimumWidth`, and the model `WindowPlacement` (parse, serialize, fit to the screens).
  `WindowPlacement` has a unit test in `Noxy.NET.Test.UnitTest`.

## Design

- `WindowPlacement` (the model, with parse/serialize/fit) is pure logic and moves into the new library, so the unit test moves with it. It needs no WinUI types, so if the builder finds it does not need the Windows target, it can sit in `Noxy.NET.Shared`
  instead; the builder decides.
- The storage the keeper reads and writes becomes a small abstraction owned by the library, a place to get and set the one placement string. The media player adapts its `IDevicePreferenceStorage` to it (or the library takes a `Func`s pair); the shape is the
  builder's call. The library knows nothing about the media player.
- The storage key and the minimum width become constructor/options values given by each app, not constants in the library. The media player passes its existing values, so stored placements keep working.
- `DeviceResetService` in the media player, which removes the stored placement, keeps working.
- WinUI is reached the way the media player does today. If the library needs the Windows App SDK or `UseMaui` to compile against it, the builder picks the lighter of the two and notes why.
- Registration: one extension method (`AddWindowStateKeeper`-style) the host calls in `MauiProgram`, plus the existing `Attach(window)` call from the lifecycle event.

## Constraints

- The media player's Windows build must stay green and its behaviour identical.
- Claude does not commit; new files are `git add`ed. One class per file.

## Left to the builder

- The exact abstraction for storage, and where `WindowPlacement` lives.
- Namespaces within the library.

## Built

Done 2026-12-09. `Noxy.NET.Shared.Windows` (net10.0-windows10.0.19041.0, `UseMaui` with the host's MauiVersion and `Microsoft.Maui.Controls`, like `MediaPlayer.Maui`) holds `WindowStateKeeper`, `IWindowPlacementStorage` (`Get()` and `Set(text)`),
`WindowStateOptions(MinimumWidth)` and `AddWindowStateKeeper(this MauiAppBuilder, int minimumWidth)`. `WindowPlacement` and `ScreenRect` are pure and went to `Noxy.NET.Shared` (namespace `Noxy.NET.Models`), not to the Windows library, so the unit tests (plain
net10.0) can still reach them; their test moved to `Test/Shared`, with a new test that pins the stored text format. The media player supplies `DevicePreferenceWindowPlacementStorage` (its `WindowPlacementKey`) and calls
`AddWindowStateKeeper(PresentationConstants.WindowMinimumWidth)`; the stored key and format are unchanged. The project is a top-level entry in `Noxy.NET.sln`, like `Noxy.NET.Shared`. A host that forgets to register `IWindowPlacementStorage` gets the
container's error naming it when the window is created. Tests 4572, all passing; the Windows host and LewdFilter build with 0 warnings. The keeper's behaviour can only be compile-checked from the command line: moving, resizing, maximising and restarting the
media player's window, and the device reset, are for the user to check by hand.
