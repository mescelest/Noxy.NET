# Deploy tool — design

Status: approved. Scope: a new Windows app, "Noxy Deploy", that replaces the three PowerShell scripts in `Noxy.NET.MediaPlayer/deploy/` (`deploy.ps1`, `install-pc.ps1`, `install-phone.ps1`). It is a shared tool (the owner's call), not part of the
MediaPlayer: the MediaPlayer server and its two apps are only the first targets, and other targets (for example the filter server) are added the same way.

## Intent

Deploying the MediaPlayer means typing answers to prompts in a console and remembering which script does what. The scripts work, but they are loose files outside the project (untracked, the config with the server's address sits next to them), they cannot ask
for a `sudo` password in a way that suits a window, and they show no status. The owner wants a small Windows app, in the style of the other Windows apps, where the server and the two client apps are managed by clicking, with the output of a run in a log.

## Goals

- One app with a link per target in a left sidebar: the MediaPlayer server, the PC app, the phone app, and Settings. The main screen shows the target's status and its actions; a log panel along the bottom shows what a run does.
- Everything the three scripts do today, ported to C#: server setup, server update (publish, upload, database migration with backup), restart, live log, SSH key login, building and installing the PC app and the phone app.
- The `sudo` password is asked in the app (once per session, in memory only), so no passwordless `sudo` rule is needed on the server.
- The steps of a run are plain C# behind small interfaces, so their order and their failure rules are unit-tested with fakes.
- Settings replace `deploy.config.json` and the questions of the scripts.

## Non-goals

- No CI, scheduling or remote triggers. A run is a person clicking.
- No installing the tools it needs (the .NET SDK, Inno Setup, the JDK, adb). It finds them, says what is missing and how to get it.
- No rollback button. A database backup is made before a migration and its file name is shown in the log; restoring it is by hand.
- No history of earlier runs: the log is of the current session (it can be copied or saved to a file).
- No other servers than the MediaPlayer's in this first version. The target list is structural, so the filter server can be added later with its own steps.
- No management of the server's operating system beyond what the setup script already does.

## Anti-goals

- The `sudo` or SSH password written to disk, the log, an exception message or a setting.
- A deploy that goes on after the server's host key changed.
- A database uploaded after its migration failed, or a migration without the backup before it.
- The service left stopped when a step fails (the scripts start it again in `finally`; so does the app).
- Two runs at once.

## Constraints

- A MAUI Blazor Windows app like Magpie and the MediaPlayer, built on `Noxy.NET.Shared.UI`, `.UI.Fluxor` and `.Windows`. Follows `docs/UI-GUIDE.md`, the project's CSS and Razor rules (no inline logic in markup, scoped CSS with `::deep` chains, tokens
  only, `StyleRuleTest`), one class per file, user text in `AppTexts`, pre-production (no compatibility fallbacks, no backfill).
- Never commits; new files are staged with `git add`.
- Local tools (`dotnet publish`, `dotnet ef`, Inno Setup's `ISCC`, `adb`, `keytool`, `apksigner`) stay child processes whose output is streamed to the log; only SSH, upload and download are done in-process.

## Approaches considered

- **A. A window that runs the existing scripts as child processes.** The scripts would get parameters and print step markers. Cheapest, and the command line keeps working. Rejected: the scripts use `ssh -t` and `sudo` throughout, a window has no terminal to
  type
  the `sudo` password into, and the server asks for one. The workarounds are a passwordless `sudoers` rule (loosens the server) or a console popup (clumsy).
- **B. Port everything to C# (chosen).** Passwords are asked in the app, status is real, steps are testable. It costs a rewrite of about 30 KB of working scripts, with the database step as the delicate part. That risk is already in the script (it pulls the
  SQLite file, migrates it here and sends it back); the port keeps the same sequence, its backup and its stop-on-failure, and pins the order with tests.
- C. An embedded terminal that shows the scripts as they are. Least work, but the user still answers every prompt, so it does not meet the goal of writing less.

The user picked B.

## Design

### Projects

- `Noxy.NET.Deploy/Noxy.NET.Deploy.Core`: targets, steps, runs, settings, the SSH and process interfaces and their implementations. No UI.
- `Noxy.NET.Deploy/Noxy.NET.Deploy.Presentation`: the Fluxor shell and run state and the run service, so the reducers can be unit-tested (the other apps do the same; the windows project cannot be referenced from tests).
- `Noxy.NET.Deploy/Noxy.NET.Deploy.WindowsApp`: the MAUI Blazor shell, pages and components.
- Tests in `Noxy.NET.Test.UnitTest/Shared/Deploy/`. The solution file gets both projects.

### Shell

Copied from the Magpie pattern (`AppLayout`, `BreakpointWatcher`, a shell state in Fluxor) but with the log at the bottom, not in a right sidebar:

```
┌ Noxy Deploy ───────────────────────────────────────────┐
│ Targets        │ MediaPlayer server  ● running         │
│ ▸ Server       │ 192.168.1.210 · music.celest.dk       │
│   PC app       │ [Update] [Restart] [Logs] [Set up…]   │
│   Phone app    │ ☑ Publish  ☑ Upload  ☑ Migrate        │
│ ────────────   ├───────────────────────────────────────┤
│   Settings     │ Log                                 ⌄ │
│                │ Building… Uploading… Migrating… ✔     │
└────────────────┴───────────────────────────────────────┘
```

- The left sidebar slides over the content on a narrow window, as in Magpie. The log panel is collapsible, opens by itself when a run starts, and keeps its height while the window is resized. One page per target; pages only compose components.
- Buttons are disabled while a run is going (one run at a time, app-wide). A run shows its steps as a checklist that ticks as the steps finish, the step now running, and a Cancel button.
- Cancel takes effect between steps and ends a running local process or transfer, except in the database steps (backup, download, migrate, upload), which always run to the end so a database is never left half-written. The service is started again afterwards.
- Before a run that stops the service, a confirm dialog lists the steps and says the service will be down meanwhile.

### Targets and actions

A target has a name, a page, a status and a list of actions; an action is an ordered list of steps with a checklist of the optional ones. `IDeployTarget` is implemented by the three targets.

**MediaPlayer server** (status: `systemctl is-active` and, when set, the domain; shown when the page opens and after each run)

- *Update* (checklist: publish and upload the app, migrate the database): stop the service, `dotnet publish -c Release -r <runtime> --self-contained`, upload, `chmod +x` the binary; then the database sequence below; start the service in `finally` and show
  `is-active`.
- *Restart*: `sudo systemctl restart <service> && systemctl is-active <service>`.
- *Logs*: `journalctl -u <service> -f` streamed into the log until Stop is pressed or the page is left.
- *Set up* (checklist: packages (ffmpeg, and Caddy when there is a domain), swap (ticked when the server has under 2000 MB), folders, secrets file and service, HTTPS (Caddy, only with a domain), publish and create the database): builds the same bash script
  from the same parts as `Invoke-ServerScript`, uploads it, runs it. The secrets file is kept if it exists, so the JWT secret never changes under logged-in users. The administrator email is asked in the dialog that confirms the run when the secrets file is
  missing. When HTTPS was chosen the page ends with the same "still to do by hand" notes (router ports 80 and 443, DNS).
- *Set up SSH key login* (a button in Settings): creates `~/.ssh/id_ed25519` if there is none and adds its public key to the server's `authorized_keys`, as `Install-SshKey` does, using the password session once.

**Database sequence** (ported step for step from `Update-Database`; the order is what the tests pin): the service is stopped; if the database file exists on the server, copy it to `<db>.bak-<yyyyMMdd-HHmmss>` on the server, then download `<db>*` (the database
and its write-ahead
files) to a scratch folder, else log that none exists; `dotnet ef database update --project <Persistence> --startup-project <API> --connection "Data Source=<local db>"`; only if that succeeded, upload the database and delete `<db>-wal` and `<db>-shm` on the
server. The
log names the backup file.

**PC app** (status: whether `ISCC` and the SDK were found): *Build installer* (and *Build and install*): `dotnet publish` of the Windows app into a scratch folder with `--self-contained`, check that `NoxyPlayer.exe` is there, run `ISCC` with
`/DSourceFolder /DAppVersion /DOutputFolder` on `installer/NoxyPlayer.iss`, check that `NoxyPlayer-Setup.exe` was made, and start it when installing. The version comes from `dotnet msbuild -getProperty:ApplicationDisplayVersion`.

**Phone app** (status: the devices `adb devices` lists): *Build and install* and *Build only*: make the signing key on the first run in `%USERPROFILE%\.noxy\android` (a keystore and a password file; the page tells the user to back that folder up and not to run
the app from the IDE until
the phone's app is signed with it), `dotnet publish` of the Android app for the target framework `NoxyAndroidTfm` reports, verify the APK's certificate with `apksigner`, and `adb install -r`.

### Settings

Stored per user in `%LOCALAPPDATA%\NoxyDeploy\settings.json` (never in the repository). One page with sections:

- **Server:** address, SSH user, a "Detect" button that connects and reads the architecture (`aarch64`→`linux-arm64`, `armv7l`→`linux-arm`, `x86_64`→`linux-x64`), memory and whether `apt-get` and `systemctl` exist, and refuses a server without them, domain,
  service name (default
  `mediaplayer`), API port (default 5000); `AppDir`, `DataDir` and `EnvFile` follow from the service name as in the script.
- **Host key:** the SHA-256 fingerprint of the server, saved on the first connect after the user confirms it in a dialog; a different one later stops everything with an explanation; "Forget host key" clears it.
- **Authentication:** the SSH key file to use (default `~/.ssh/id_ed25519`, used when it exists and is accepted) with the password as the fallback; the "Set up key login" button.
- **Local tools:** the repository folder (found by walking up from the app, else asked), the paths of `adb` (default `C:\Android\sdk\platform-tools\adb.exe`), the Android SDK and `ISCC`, each with a "found / not found" mark.
- The password is never a setting. It is asked in a dialog when a run needs it (SSH or `sudo`), kept in memory for the rest of the session, and dropped when the app closes.

### Core

- `IRemoteSession`: `Run(command, onLine, ct)` (with the `sudo` password when the command contains `sudo`: sent as `sudo -S -p ''` with the password on stdin), `Stream(command, onLine, ct)` for the logs, `Upload(localPath, remotePath)`,
  `Download(remoteGlob, localFolder)`. The
  implementation uses an SSH library (SSH.NET); the host key check is the library's host key event, wired to the saved fingerprint.
- `ILocalProcess`: `Run(file, arguments, workingFolder, onLine, ct)` returning the exit code, with the output lines streamed.
- `DeployStep`: a name, whether it may be cancelled, and `Run(context)`; a step that returns a failure or throws stops the run with the message. `DeployRun` runs the steps in order, reports each step's start and end and each log line, keeps the "start the
  service
  again" step in `finally`, and records the result.
- `LogLine` carries the text and a level (info, step, warning, error); the password is replaced by `••••` in anything that reaches a `LogLine`.
- Fluxor state: the shell (sidebar, log open and height) and the run (target, steps with their states, the lines). The reducers are unit-tested.

### Retiring the scripts

The scripts stay where they are until the app has done a real update, a restart and a log view on the owner's Pi, and built the PC and phone apps. Then the owner says so, and the `deploy/` folder is removed (the Inno Setup file `installer/NoxyPlayer.iss` moves
next to the Deploy app or stays, as the builder finds simplest, since `ISCC` is given its path).

## Phases

Each phase ends with something the owner can use.

1. The shell, Settings (server, host key, key login, local tools), the SSH session and the **server**'s Update, Restart and Logs, with the database sequence and its tests.
2. **Set up** a new server.
3. The **PC app** and **phone app** targets.
4. Retire the scripts.

## Tests

Unit (with a fake `IRemoteSession` and a fake `ILocalProcess`): the order of the Update steps (stop, publish, upload, `chmod`, backup, download, migrate, upload database, delete write-ahead files, start); no upload of the database when the migration fails; no
migration without the backup before it; the service is started again when a step fails and when the run is cancelled; Cancel is ignored inside the database steps; the architecture-to-runtime map and the refusal of a server without `apt-get` or `systemctl`; the
bash
script of the setup built from each combination of parts (including that the secrets file is kept); the host key policy (first connect asks, same fingerprint passes, different stops); the password never appears in a `LogLine`, an exception message or the
settings file; quoting of paths
with spaces; the settings file round trip; the shell and run reducers. By hand, on the Pi: Update, Restart, Logs, Set up on a spare server if there is one, and the PC and phone builds.

## Calls made without being asked

- Name "Noxy Deploy", folder `Noxy.NET.Deploy` with `.Core`, `.Presentation` and `.WindowsApp`, at the repository root like `Noxy.NET.MusicTool` (an app, so not in `Shared/`, which holds libraries); the spec is filed under `shared` and the tests under
  `Noxy.NET.Test.UnitTest/Shared/Deploy/`.
- SSH.NET as the library; settings in `%LOCALAPPDATA%\NoxyDeploy`; Fluxor for shell and run state.
- One server profile for now; the target list is structural.
- The password is asked once per session and held in memory only.
- Cancel is refused inside the database steps; the log is not kept between sessions.
- The Android signing key stays where the script puts it (`%USERPROFILE%\.noxy\android`).

## Left to the builder

- The SSH.NET details (a shell stream for `sudo -S`, `ScpClient` or SFTP for transfers, the keep-alive), and the package version in `Directory.Packages.props`.
- Finding the repository folder, the icons, the exact step texts, and the dialogs (host key, password, confirm) from the existing dialog components.
- Whether a step is a class each or a few classes with parameters, following "logical classes, not helpers".
- How the status of the phone page refreshes (on open and after a run is enough).

## Built

### The tool (all four phases)

- `Noxy.NET.Deploy` with `.Core`, `.Presentation` and `.WindowsApp`: the server's Update, Restart, Logs and Set up, the PC app and phone app targets, and Settings. Magpie's server was added as a second server target.
- The Inno Setup file is `Noxy.NET.Deploy/installers/NoxyPlayer.iss`.
- The three scripts and `deploy.config.json` were removed on 2026-12-23, on the owner's word that the app works.
- Checked: the unit suite (5779 pass) and a Windows build with no warnings. The look and the SSH session have no tests; they are checked by using the app.
- **Where it differs:** the status is read on "Check" and after a run, not when a page opens, so opening a page never asks for a password or host key. A wrong `sudo` password is recognised by `sudo`'s "Sorry, try again" line. The phone is checked before the
  build, not after it.
- **Known and left:** the log draws every line again on each batch (no virtualisation); a cancel waits 3 seconds before sending Ctrl-C.

### Start the database over (2026-12-23)

A server action for every application: stop the service, publish and upload the app (ticked), copy the database and its write-ahead file aside on the server, make an empty database here from the migrations, upload it, start the service. The confirm dialog says
that everything in the database is deleted. Tried on the Magpie server on 2026-12-23: it worked.
