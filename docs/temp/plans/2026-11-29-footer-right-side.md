# Footer Right Side Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The footer's right side becomes smaller: a timer that can show the time left (always, in a small window), a volume icon that mutes on press and opens a vertical slider on hover, the queue button, and an icon-only device picker.

**Architecture:** The rules are small classes in `Noxy.NET.MediaPlayer.Presentation`, unit tested there: `Volume` (mute and unmute) and `TimerDisplay` (the text and what the timer allows). The timer choice is a device preference in a small Fluxor feature, as the sidebar's is. A new breakpoint flag tells the component when the window is small. `MediaOutputControls` and `DevicePicker` (App) use these.

**Tech Stack:** C# 14, Fluxor, xUnit v3, Blazor (MAUI), scoped CSS.

**Spec:** `docs/specs/mediaplayer/2026-11-29-footer-right-side-design.md`

## Global Constraints

- No commits (project rule): `git add` new files, never `git commit`. Say before a change when unsure what the user wants; the user approves the plan before work starts.
- Test command: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*<Name>"` (no filter runs all). App compile check: `dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.App/Noxy.NET.MediaPlayer.App.csproj -f net10.0-windows10.0.19041.0 -p:OutDir=<scratchpad>/appout/` (the user's running app locks `bin/`).
- Component styles hold no size literals (`StyleRuleTest.NoComponentStyle_HoldsASizeLiteral`) and every variable that is read is defined (`StyleRuleTest.VariablesCss_DefinesEveryVariableTheUiLibrariesAndTheAppRead`). The only literal is the media condition in `breakpoints.css`.
- The one new CSS variable is `--layout-footer-compact` (approved with the spec); no other.
- `::deep` is followed by `>` and the chain goes down the whole tree.
- Controls look like the rest of the UI (the existing popover surface, buttons, icon sizes); a row or bar does not change size when a state changes.
- Texts go in `AppTexts.resx` and `AppTexts.Designer.cs` (both are checked in).
- A failed preference read or write is logged with the exception type only and never stops the app (as `FeatureShellEffects`). A stored value that is missing or unreadable means the first value (time played).
- Pre-production: no compatibility with older stored values.
- The window width at which the footer is small is `1280px`; `--layout-footer-compact: 1` is set by `@media (max-width: 1280px)`.

## Review Focus

- A duration of zero (unknown), a position past the duration, a fractional position, and a track of an hour or more: the timer text is right and never negative.
- Muting when the volume is already 0 from the slider with nothing remembered: unmuting gives 50%; the remembered level follows the volume while it is above 0 (also when another device changes it).
- A stored timer choice that is unreadable gives the time played; a failing store or restore is logged by type only.
- The device reset removes the stored timer choice and puts the time played back.
- The window crossing 1280px while the app is open: the timer changes (watcher raises on change), and no restart is needed.
- The device picker while offline: its tooltip is still the reason it is off; its accessible name is still the device label.
- The volume popover does not close on the way from the icon to the slider (the gap), and closes on Escape, on leaving, and on a press outside.

---

### Task 1: `Volume` (mute and unmute)

**Files:**
- Create: `Noxy.NET.MediaPlayer.Presentation/Models/Volume.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/VolumeTest.cs`

**Interfaces:**
- Produces, on `public sealed record Volume(int Percent, int RememberedPercent, int UnmutePercent)` (a plain record; every change gives a new value):
  - The level to unmute to when nothing is remembered is a third member of the record, `UnmutePercent` (the setting, 1 to 100).
  - `static Volume Of(int percent, int rememberedPercent, int unmutePercent)`: clamps both to 0..100; when `percent > 0` the remembered level is `percent`; else it is `rememberedPercent` if above 0, else `DefaultRememberedPercent`.
  - `bool IsMuted` (`Percent == 0`).
  - `Volume Toggle()`: muted → `Of(RememberedPercent, RememberedPercent)`; not muted → `Of(0, Percent)`.
  - `Volume WithPercent(int percent)`: the slider moved: `Of(percent, RememberedPercent)`.

- [ ] **Step 1: Write the failing tests** (name → assertion):
  - `Of_RemembersTheLevel_WhileItIsAboveZero` (`Of(70, 20)` → remembered 70).
  - `Of_AtZero_KeepsTheLevelBefore` (`Of(0, 30)` → remembered 30); `Of_AtZero_WithNothingRemembered_RemembersTheDefault` (`Of(0, 0)` → 50).
  - `Of_ClampsBothTo0And100` (`Of(150, -5)` → percent 100; `Of(-3, 150)` → percent 0, remembered 100).
  - `Toggle_WhenNotMuted_MutesAndRemembersTheLevel` (`Of(70, 50).Toggle()` → percent 0, remembered 70, `IsMuted`).
  - `Toggle_WhenMuted_PutsTheRememberedLevelBack` (`Of(0, 70).Toggle()` → percent 70).
  - `Toggle_TwiceReturnsToTheStart` (from `Of(40, 40)`).
  - `Toggle_WhenMutedWithNothingRemembered_GivesTheDefault` (`Of(0, 0).Toggle()` → 50).
  - `WithPercent_ToZero_IsMuted_AndKeepsTheLevelBefore` (`Of(60, 60).WithPercent(0)` → percent 0, remembered 60).
  - `WithPercent_UpFromZero_IsUnmuting` (`Of(0, 60).WithPercent(35)` → percent 35, remembered 35, not muted).
  - `ALevelChangedWhileMuted_IsRemembered` (`Of(0, 60).WithPercent(25).Toggle()` → muted at 0, remembered 25).
- [ ] **Step 2: Run** `-class "*VolumeTest"`. Expected: compile failure (type missing).
- [ ] **Step 3: Implement `Volume`** with the signatures above.
- [ ] **Step 4: Run** the same filter. Expected: PASS.
- [ ] **Step 5: Stage** the new files.

---

### Task 2: `TimerDisplay`

**Files:**
- Create: `Noxy.NET.MediaPlayer.Presentation/Models/TimerDisplay.cs`
- Test: `.../MediaPlayer/Presentation/TimerDisplayTest.cs`

**Interfaces:**
- Produces: `public sealed record TimerDisplay(string Text, bool CanToggle, bool ShowsRemaining)` with `static TimerDisplay Of(TimeSpan position, TimeSpan duration, bool showRemaining, bool isCompact)`:
  - Duration zero or less (unknown): `Text` is the position alone (`m:ss`), `CanToggle` false, `ShowsRemaining` false, in both sizes.
  - Compact: `Text` is `-` and the time left alone, `CanToggle` false, `ShowsRemaining` true (the choice is ignored).
  - Wide: `Text` is `<position> / <total>` or `-<left> / <total>` by `showRemaining`; `CanToggle` true; `ShowsRemaining` is `showRemaining`.
  - The time played is cut to whole seconds, the time left is rounded up to whole seconds (so the two always add up to the total), and the time left is never below zero. A time is `m:ss`, the minutes not wrapped at an hour (as `MediaOutputControls.Format` does now).

- [ ] **Step 1: Write the failing tests:**
  - `Wide_ShowingPlayed`: `Of(10s, 180s, false, false)` → `"0:10 / 3:00"`, can toggle, not remaining.
  - `Wide_ShowingLeft`: `Of(10s, 180s, true, false)` → `"-2:50 / 3:00"`, can toggle, remaining.
  - `Compact_IsTheTimeLeftOnly_WhateverTheChoice`: both choices → `"-2:50"`, cannot toggle, remaining.
  - `AtTheStart_TheTimeLeftIsTheTotal`: `Of(0, 180s, true, false)` → `"-3:00 / 3:00"`.
  - `AFractionalPosition_PlayedIsCut_LeftIsRoundedUp`: `Of(10.4s, 180s, false, false)` → `"0:10 / 3:00"` and with `true` → `"-2:50 / 3:00"` (169.6s left rounds up to 170s).
  - `PastTheEnd_TheTimeLeftIsZero_NotNegative`: `Of(181s, 180s, true, false)` → `"-0:00 / 3:00"`.
  - `UnknownDuration_ShowsThePlayedTimeOnly` (`Of(10s, 0, true, false)` and `Of(10s, 0, true, true)` → `"0:10"`, cannot toggle, not remaining).
  - `AnHourOrMore_TheMinutesAreNotWrapped`: `Of(0, 3725s, false, false)` → `"0:00 / 62:05"`.
- [ ] **Step 2: Run** `-class "*TimerDisplayTest"`. Expected: compile failure.
- [ ] **Step 3: Implement `TimerDisplay.Of`** per the rules above.
- [ ] **Step 4: Run** the filter. Expected: PASS.
- [ ] **Step 5: Stage** the new files.

---

### Task 3: The timer choice as a device preference

**Files:**
- Create in `Noxy.NET.MediaPlayer.Presentation/Features/PlayerTimer/`: `FeaturePlayerTimerState.cs`, `ActionPlayerTimerModeSet.cs`, `ActionPlayerTimerModeRestored.cs`, `FeaturePlayerTimerReducers.cs`, `FeaturePlayerTimerEffects.cs`
- Modify: `Presentation/PresentationConstants.cs` (the key), `Presentation/Services/DeviceResetService.cs` (`ResetPreferences`)
- Test: `.../MediaPlayer/Presentation/FeaturePlayerTimerTest.cs`; extend `.../DeviceResetServiceTest.cs`

**Interfaces:**
- Consumes: `IDevicePreferenceStorage`, `ActionShellStarted` (`Features/Shell`); the pattern of `FeatureShellEffects` and its test (`FeatureShellEffectsTest`).
- Produces:
  - `PresentationConstants.TimerShowRemainingKey = "timerShowRemaining"`.
  - `[FeatureState] record FeaturePlayerTimerState { bool ShowRemaining { get; init; } }` (false at first).
  - `record ActionPlayerTimerModeSet(bool ShowRemaining)` (the user pressed the timer: reduced and stored); `record ActionPlayerTimerModeRestored(bool ShowRemaining)` (reduced, not stored).
  - Reducers `ReduceSet`, `ReduceRestored` (`public static`, as `FeatureShellReducers`).
  - `FeaturePlayerTimerEffects(IDevicePreferenceStorage storageDevicePreference, ILogger<FeaturePlayerTimerEffects> logger)` with `[EffectMethod] Task Store(ActionPlayerTimerModeSet, IDispatcher)` and `Task Restore(ActionShellStarted, IDispatcher)` (dispatches `ActionPlayerTimerModeRestored` with the stored value; a missing or unreadable value dispatches `false`). The stored text is `"true"` or `"false"`.
  - `DeviceResetService.ResetPreferences` also removes the key and dispatches `ActionPlayerTimerModeRestored(false)`.

- [ ] **Step 1: Write the failing tests** (as `FeatureShellEffectsTest`, with `FakeDevicePreferenceStorage`, `FakeDispatcher`, `FakeLogger<>`):
  - `Set_IsStored_AndRestoredOnStart` (theory `true`, `false`).
  - `AMissingStoredValue_RestoresTheTimePlayed`; `AnUnreadableStoredValue_RestoresTheTimePlayed` (theory `""`, `"maybe"`, `"0"`).
  - `ARestoreThatFails_RestoresTheTimePlayed_AndIsLoggedByTypeOnly`; `AStoreThatFails_DoesNotThrow_AndIsLoggedByTypeOnly`.
  - `Reducers_SetTheState` (`ReduceSet` and `ReduceRestored` both give `ShowRemaining` as in the action).
  - In `DeviceResetServiceTest`: `ResetPreferences_RemovesTheTimerChoice_AndRestoresTheTimePlayed` (the key is gone, one `ActionPlayerTimerModeRestored(false)` dispatched).
- [ ] **Step 2: Run** `-class "*FeaturePlayerTimerTest"` and `-class "*DeviceResetServiceTest"`. Expected: compile failure.
- [ ] **Step 3: Implement** the feature, the constant and the reset change.
- [ ] **Step 4: Run** both filters. Expected: PASS.
- [ ] **Step 5: Stage** the new and changed files.

---

### Task 4: The small-window flag and the breakpoint watcher

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/wwwroot/css/variables.css` (define `--layout-footer-compact: 0;` next to `--layout-narrow: 0;`), `wwwroot/css/breakpoints.css` (add `@media (max-width: 1280px) { :root { --layout-footer-compact: 1; } }`)
- Rename (`git mv`): `Components/Layouts/NarrowWatcher.razor` (+ `.js`) → `BreakpointWatcher.razor` (+ `.js`); the type name and `GetComponentPath(typeof(...))` follow.
- Modify: `Components/Layouts/MainLayout.razor:6` (the only use)

**Interfaces:**
- Produces: `BreakpointWatcher` with `[Parameter, EditorRequired] public required string Flag { get; set; }` (a custom property name, for example `"--layout-narrow"`) and the existing `[Parameter] EventCallback<bool> OnChanged`. The script's `IsNarrow()` becomes `IsFlagSet(flag)` and `Watch(key, dotNetReference, methodName, flag)`; it still tells .NET on the first read and when the value changes. `MainLayout` uses `<BreakpointWatcher Flag="--layout-narrow" OnChanged="OnNarrowChanged"/>`.

- [ ] **Step 1: Make the changes** above (no unit test: it is a component and a stylesheet).
- [ ] **Step 2: Run the whole unit suite and compile the App.** Expected: all PASS (this includes the two `StyleRuleTest` rules about literals and defined variables), App 0 errors.
- [ ] **Step 3: Stage** the renamed and changed files.

---

### Task 5: The timer in `MediaOutputControls`

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Components/MediaControls/MediaOutputControls.razor` and `.razor.css`
- Modify: `Resources/AppTexts.resx`, `Resources/AppTexts.Designer.cs`: `PlayerTimerPlayed` ("Time played. Press to show the time left"), `PlayerTimerLeft` ("Time left. Press to show the time played"), `PlayerTimeLeft` ("Time left"), `PlayerTimePlayed` ("Time played")

**Interfaces:**
- Consumes: Task 2's `TimerDisplay.Of`, Task 3's `FeaturePlayerTimerState` / `ActionPlayerTimerModeSet`, Task 4's `BreakpointWatcher`.
- Produces: `MediaOutputControls` inherits `BaseComponentElementFluxor` (so it follows the timer state) and injects `IState<FeaturePlayerTimerState>` and `IDispatcher`. It holds `_isCompact` from `<BreakpointWatcher Flag="--layout-footer-compact" OnChanged="...">`. The old `Time` and `Format` members go. The timer is `TimerDisplay.Of(Display.Position, Display.Duration, state.ShowRemaining, _isCompact)`: a `<button type="button" class="time">` when `CanToggle` (a press dispatches `ActionPlayerTimerModeSet(!state.ShowRemaining)`; `aria-label` is `PlayerTimerPlayed` or `PlayerTimerLeft` by `ShowsRemaining`), otherwise a `<span class="time">` with `aria-label` `PlayerTimeLeft` (when `ShowsRemaining`) or `PlayerTimePlayed`. The text has fixed-width digits (`font-variant-numeric: tabular-nums`) and no size literal.

- [ ] **Step 1: Make the changes** above.
- [ ] **Step 2: Compile the App and run the suite.** Expected: App 0 errors, all PASS.
- [ ] **Step 3: Check by hand** (the user's app): pressing the timer switches between `0:10 / 3:00` and `-2:50 / 3:00` in a wide window; below 1280px it is `-2:50` and does not respond to a press; the choice survives a restart; with nothing playing it reads `0:00` and does not respond.
- [ ] **Step 4: Stage** the files.

---

### Task 6: The volume icon: mute and the vertical slider

**Files:**
- Modify: `MediaOutputControls.razor` and `.razor.css`
- Modify: `AppTexts.resx` / `.Designer.cs`: `PlayerMute` ("Mute"), `PlayerUnmute` ("Unmute")

**Interfaces:**
- Consumes: Task 1's `Volume`; the existing `OnVolumePreview` and `OnVolumeChanged` parameters (percent as `int`), the `Popover` component (`Open`, `OpenChanged`, `Side`, `Align`, `Anchor`), `PopoverSurface`.
- Produces: the volume block is an icon `Button` (`IsIcon`, Ghost) and, next to it, a `Popover` (`Side="PlacementSideEnum.Top"`) with the same `input type="range"` as now, turned vertical (`writing-mode: vertical-lr; direction: rtl`, its length from an existing size variable). A press on the icon calls `OnVolumeChanged` with `Volume.Of(VolumeCurrent, _remembered).Toggle().Percent`; the button has `aria-pressed` (muted) and an `aria-label` of `PlayerMute` or `PlayerUnmute`; its icon is `volume_off` while the volume is 0, else `volume_up`. `_remembered` is a field that follows `Display.VolumePercent` while that is above 0. The popover opens on `@onmouseenter` and `@onfocusin` of the block (the icon and the popover are inside it) and closes on `@onmouseleave` after a short delay (so it does not close in the gap), on Escape, and on a press outside; `OpenChanged` keeps the field in step. The slider's handlers (`InputVolumeHandler`, `ChangeVolumeHandler`, the tail handling and `_dragVolume`) stay as they are.

- [ ] **Step 1: Make the changes** above.
- [ ] **Step 2: Compile the App and run the suite.** Expected: App 0 errors, all PASS.
- [ ] **Step 3: Check by hand:** hovering the icon opens the slider above it and it stays while the pointer moves to it; dragging works as before (the preview, the value kept on release); pressing the icon mutes (slider at 0, muted icon) and again restores the level; dragging up from 0 unmutes; Tab to the icon opens the slider; Escape closes it; muting while controlling another device mutes that device.
- [ ] **Step 4: Stage** the files.

---

### Task 7: The device picker as an icon

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Components/Settings/DevicePicker.razor` (lines 9-12), `DevicePicker.razor.css` (the `.label` rules)

**Interfaces:**
- The trigger button shows only the `devices` icon. `aria-label` is `DeviceLabel`; `title` is `IsOfflineReason` when offline (as now) and otherwise `DeviceLabel`. The `.label` element and its rules (the `:has(.trigger[data-popover-open]) .label` rule too) are removed. The list is unchanged.

- [ ] **Step 1: Make the changes** above.
- [ ] **Step 2: Compile the App and run the suite.** Expected: App 0 errors, all PASS.
- [ ] **Step 3: Check by hand:** the footer's right side is the timer, the volume icon, the queue button and the device icon; hovering the device icon shows the name; offline it still shows the reason; the list opens as before; the footer fits in a narrower window than before.
- [ ] **Step 4: Stage** the files.

---

### Task 8: Verification

- [ ] **Step 1: Run the whole unit suite**: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`. Expected: 0 failed.
- [ ] **Step 2: Compile the App.** Expected: 0 errors.
- [ ] **Step 3: Search for leftovers**: `Grep` for `NarrowWatcher`, `IsNarrow()` in the script, `.label` in `DevicePicker.razor.css`, and the old `Format(` of `MediaOutputControls`. Expected: no matches.
- [ ] **Step 4: Report** what was checked by hand and what was not (the footer cannot be driven from the command line).
