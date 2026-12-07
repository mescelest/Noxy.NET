# Handoff — Android client (2026-12-06)

Continues `docs/temp/handoffs/HANDOFF-2026-12-05-android-client.md` (read it first: projects, how to build/install/test, project rules, known gaps). Spec: `docs/specs/mediaplayer/2026-12-05-android-client-design.md`. Plan: `docs/temp/plans/2026-12-05-android-client.md`. Ledger: `docs/temp/ledger-android.md`.
Nothing is committed (CLAUDE.md / memory: never commit; `git add` new files). The user's own uncommitted `SettingCatalog.cs` edit still causes the 3 known `HandlerSettingListTest` failures.

User direction unchanged: **function first, design later.**

## Done this session

1. **Android build was broken** by `Maui/Services/FileSaver.cs`: Windows-only `using`s sat outside `#if WINDOWS`. Moved inside the block. Build is 0 errors again.
2. **Settings page (phone)**, on the user's request:
   - Layout is label left, input right (as before). The help text is no longer in the row: a new `AndroidApp/Components/Settings/SettingHelp` (a "?" ghost icon button with `popovertarget` + `Popover` with `PopoverSurface`) shows it. New text `SettingHelpButton` ("Explanation") in `AndroidTexts.resx` + Designer (edited by hand).
   - The label is a real `<label for>` for the input in `SettingNumber` and `SettingToggle` (`InputID` = `setting-<SettingKey>`; `ID` passed to `InputControlInteger` / `InputControlCheckbox`). Error `MessageBox` sits on its own line under the row (`.messages`, `flex-flow: row wrap`).
   - The user confirmed: "It all works now".
3. **Seek bar lag** (user: "follows it, but it's very slow and animated"): `UI.Shared/Components/Elements/SeekBar.razor` now has `_isDragging` (set in `InputHandler`, cleared in `ChangeHandler`), rendered as `data-dragging`; `SeekBar.razor.css` turns the 250 ms `--seek-progress` transition off for `.SeekBar[data-dragging]` as well as `:active`. Reason: the Android web view does not reliably keep `:active` during a touch drag. Shared with Windows. Built and installed on the phone, **NOT yet tested by the user**.
   - If it is still slow: the cause is the Blazor round trip per `input` event (`InputElementRange` -> `FullPlayer.InputSeek` -> re-render sets the value). Then the bar needs to follow the thumb natively (e.g. a small JS module setting `--seek-progress` on input) instead of waiting for the render.
   - Known wrinkle: the web view reports the last `input` after `change` (see `FullPlayer._committedSeconds`); that tail input sets `_isDragging` again and nothing clears it until the next change, so the glide stays off until the next drag. Harmless but untidy.

## Still to verify on the device (from the 12-05 list)
- Settings persistence: device name and toggle/number values after force-close + reopen (the user did not say).
- Seek bar of a *controlling* device after the duration fix (needs desktop app running).
- Network change while controlling; swipe-away release (`AppCloser`); desktop controlling the phone; device name in the desktop list.
- Never tested: email+password sign-in, sign-out round trip, Doze / OEM battery killer, gapless at crossfade 0.

## Then (unchanged order)
Phone actions (add to queue, play next, add to playlist, playlist create/edit/delete, song detail), missing settings, status-feedback UX pass, invite-code dialog, hygiene list, finish (spec "Built" section, delete plan + ledger, `/code-review`, user decides on commit).

## Practical notes learned
- Install command and scratch `global.json` folder: see the 12-05 handoff. Scratch folder this session: `C:\Users\Noxy\AppData\Local\Temp\claude\s\621625754192\scratchpad\build` (gone after a reboot; recreate with `{"sdk":{"version":"10.0.404","rollForward":"disable"}}`).
- If `-t:Install` fails with XAFD7000 "actively refused": run `/c/Android/sdk/platform-tools/adb.exe start-server`, then retry.
- **Python edit scripts:** never `open(p,'w').write(open(p).read()...)` in one expression — the write-open truncates the file before the read (this emptied `SettingNumber.razor` / `SettingToggle.razor` once; restored from git and redone). Read first into a variable.
- Line endings: the repo files are CRLF in places; scripts here preserved them per file, `SeekBar.razor` was written with LF (git warns, harmless).
- Device: serial 3B15AS01HSM00000, currently connected; app `com.noxy.net.mediaplayer/crc64e5721505c7bae59c.MainActivity`.
