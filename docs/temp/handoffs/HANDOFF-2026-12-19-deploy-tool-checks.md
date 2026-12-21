# Handoff: Noxy Deploy, what to check by hand

Spec: `docs/specs/shared/2026-12-18-deploy-tool-design.md`. Plan: `docs/temp/plans/2026-12-18-deploy-tool.md`. Ledger (rulings): `docs/temp/ledger-deploy-tool.md`.

Tasks 1 to 13 are built. The Deploy unit tests pass (196/196) and the app compiles. **Nothing has been run for real**: not the UI, not the SSH session, not a real publish, `ISCC` or `adb`. Task 14 (retire the old scripts) waits until the checks below are done.

## Start

Run the app: `Noxy.NET.Deploy/Noxy.NET.Deploy.WindowsApp` (assembly `NoxyDeploy`). Settings are saved in `%LOCALAPPDATA%\NoxyDeploy\settings.json`. They hold no passwords.

## 0. Look (nothing here has been seen)

- [ ] Left sidebar with Server, PC app, Phone app, Settings. `/` goes to Server.
- [ ] The log panel at the bottom: opens on a run, toggles, clears, scrolls to the end.
- [ ] Narrow window (under about 45rem): the sidebar becomes an overlay with a toggle and a scrim.
- [ ] Settings, the target headers, the action cards, the run checklist, the three dialogs. Look for broken spacing, missing colours, cut-off text.
- [ ] Close the window during a run: a dialog asks. "Close anyway" cancels the run, waits for it to end, then closes.

## 1. Settings

- [ ] Fill in the server address, user, service name, port and domain (empty for none). Save. The toast says it was saved. A bad service name (`My Service`, `a;b`) is refused.
- [ ] The repository folder is filled in on its own (the folder holding `Noxy.NET.sln`). The paths for adb, the Android SDK and ISCC show a missing mark when wrong.
- [ ] **Set up key login** makes a key if it is missing, installs it on the server (asks the server password), and later connections stop asking for the login password.

## 2. Server (the Pi)

Run these in order. Have the Pi's sudo password ready.

- [ ] **Detect the server** (Settings): the runtime and RAM are filled in and shown. On a server that is not Debian-like with systemd, it refuses with a reason.
- [ ] First connection asks to trust the host key. Trust it: it is saved. Settings, **Forget the host key**: the next connection asks again.
- [ ] **Check** on the Server page: Running, Not running, or "does not exist on the server yet".
- [ ] **Update the server**, both options ticked. The confirm dialog lists the steps and says the service will be down. The password dialog appears for sudo. Steps tick off in the checklist. The service is running again at the end.
- [ ] Check the database order in the log: stop, backup `<db>.bak-<timestamp>`, download, migrate locally, upload, remove `-wal` and `-shm`. Check the backup exists on the Pi.
- [ ] **Update** with only "Publish" ticked, then only "Migrate" ticked. Nothing ticked is refused with a message.
- [ ] **Restart the service**: runs at once, no confirm.
- [ ] **Show the live log**: lines stream. **Cancel** ends it as done, not failed.
- [ ] **Cancel during the publish step** of an update: the service is started again. The log says so.
- [ ] **Wrong sudo password**: a clear error, and the password is not kept for the next try. The password never shows in the log (it shows as `••••`).
- [ ] **Pull the network cable** during an update after the stop step: the run fails, and the log warns that the service may still be stopped. Start it with Restart afterwards.
- [ ] **Set up the server** only on a spare or new server: the options follow the settings (HTTPS only with a domain, swap ticked when RAM is under 2000 MB). The admin email is asked only when `/etc/<service>.env` is missing. Run it a second time: the secrets file is kept ("exists, kept as it is").

## 3. PC app

- [ ] Status after **Check**: ready, or "Inno Setup was not found" (then `winget install JRSoftware.InnoSetup`).
- [ ] **Build the installer only**: `NoxyPlayer-Setup.exe` appears under `%TEMP%\NoxyDeploy\pc-installer` and nothing is started.
- [ ] **Build and install**: the installer starts and the app is not waited for. A second run replaces the first (no stale files).

## 4. Phone app

- [ ] Check with a phone attached (USB debugging on): "Phone connected" with the serial. No phone, two phones, and "unauthorized" each give their own message.
- [ ] First run only: the key is created in `%USERPROFILE%\.noxy\android` and the log shows two warnings (back that folder up; do not run from the IDE until the phone's app is signed with it). **Back that folder up.**
- [ ] **Build the APK only**: the log shows the SHA-1 of the key and that the APK is signed with it. adb is not called.
- [ ] **Build and install**: the phone is checked before the build, then the APK is installed and the log ends with "Installed.". If the app on the phone has another signature, the message tells you to uninstall it first.

## Known limits (not bugs to report)

- `SshRemoteSession` (pty handshake, sudo prompt answering) is the least tested part: if a command hangs or a prompt is missed, start there.
- The log keeps the last 5000 lines and re-renders them per batch, so a very long live log may feel slow.
- After a cancel there can be a wait of about 3 seconds before Ctrl-C reaches the server.
- The key folder for the phone is fixed, not a setting.

## When it all works

1. Tell me, and I will append a "Built" section to the spec with what was verified by hand.
2. Task 14: remove `deploy.ps1`, `install-pc.ps1`, `install-phone.ps1` (and, only with your yes, `deploy.config.json`). Keep `installer/NoxyPlayer.iss`.
3. Delete the plan and the ledger.

Unrelated, still open: the lyrics lookup needs the server deployed (new endpoints, no migration, optional `LyricsSource:Contact`, outbound HTTPS to lrclib.net). Its UI has not been hand-checked either. Known unrelated test failure: `ParameterRuleTest.NoOptionalParameter_IsANonNullableValueType` (`Playlist.razor`).
