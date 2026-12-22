# Deploy tool: the item filter (Magpie)

Status: approved and built (see "Built" at the end). Builds on `2026-12-18-deploy-tool-design.md`, whose "other targets are added the same way" this is the first use of.

## Intent

Noxy Deploy deploys the MediaPlayer only: its server (the Pi), its PC app and its phone app. The item filter (Magpie) now has a server too (`Noxy.NET.PoE2ItemFilter.API`, with publish and subscribe) and a Windows app. The owner wants to deploy both from the
same tool,
the way the MediaPlayer is deployed, instead of by hand.

## Goals

- Magpie's **server** (update, restart, live log, set up) and **PC app** (build installer, build and install), with the same steps, safety rules and checklists as the MediaPlayer's.
- Both applications on the **same Pi**: one SSH connection and host key, two services side by side, each with its own service name, port, folders, secrets file and database.
- No second copy of the update, setup and database logic: the MediaPlayer's targets and Magpie's are the same code, driven by a description of the application.

## Non-goals

- A phone app for Magpie (it is Windows only).
- Magpie's API on a different machine than the MediaPlayer's. One server entry in Settings.
- Retiring the MediaPlayer scripts, or any change to what a MediaPlayer deploy does.
- Installing tools, rollback, run history (as in the base spec).

## Anti-goals

- A MediaPlayer deploy that behaves differently after this change. The existing Deploy tests stay green unchanged in meaning.
- One application's setup or update touching the other's service, folders, secrets file, database or Caddy block.
- Magpie's database migrated with the MediaPlayer's migrations, or the reverse.

## Approaches

- **A. Generic targets driven by a `DeployApp` description (chosen).** The server and PC targets and their steps read paths, names and files from the app they were made for. Cost: the MediaPlayer-specific constants in `RepoPaths`, `ServerSettings`,
  `SetupScript`,
  `DatabaseUpdateStep`, `PcBuild` and `PublishPcAppStep` move into the description; the existing tests are the safety net.
- B. Copy the MediaPlayer targets for Magpie. Fast and leaves MediaPlayer untouched, but the update, setup and database sequence would exist twice and drift. Rejected.
- C. Server only now, PC app later. Smaller, but not what was asked.

## Design

### `DeployApp`

A value (Core, `Models`) with the facts that differ between applications; `DeployApp.MediaPlayer` and `DeployApp.Magpie` are the two instances.

| Fact                                   | MediaPlayer                                                | Magpie                                                           |
|----------------------------------------|------------------------------------------------------------|------------------------------------------------------------------|
| Name (sidebar, titles)                 | MediaPlayer                                                | Magpie                                                           |
| Project folder below the repository    | `Noxy.NET.MediaPlayer`                                     | `Noxy.NET.PoE2ItemFilter`                                        |
| API, Persistence, Windows app projects | `…MediaPlayer.API` / `.Persistence` / `.WindowsApp`        | `…PoE2ItemFilter.API` / **`.ServerPersistence`** / `.WindowsApp` |
| Default service name, default port     | `mediaplayer`, 5000                                        | `magpie`, 5001                                                   |
| Database file name                     | `Noxy.NET.MediaPlayer.sqlite`                              | `Noxy.NET.PoE2ItemFilter.sqlite`                                 |
| API binary on the server               | `Noxy.NET.MediaPlayer.API`                                 | `Noxy.NET.PoE2ItemFilter.API`                                    |
| Server packages                        | ffmpeg                                                     | none                                                             |
| Media folder and `Storage__RootPath`   | yes                                                        | no (see "To check")                                              |
| Installer: script, setup file, exe     | `NoxyPlayer.iss`, `NoxyPlayer-Setup.exe`, `NoxyPlayer.exe` | `Magpie.iss`, `Magpie-Setup.exe`, `Magpie.exe`                   |
| Has a phone app                        | yes                                                        | no                                                               |

The project paths are `RepoPaths` for an app (`new RepoPaths(repoFolder, app)`); the steps read `context.Paths`, as they do now.

### Settings

- The **server** (address, user, runtime, memory, host key, key file) stays one entry. What belongs to one application (service name, port, domain) moves into a per-application `AppServerSettings`, one for each app in `DeploySettings`. `ServerSettings` keeps
  the machine's facts and yields the
  application's folders from the service name as it does now (`AppDir`, `DataDir`, `EnvFile`, and `RemoteDb` from the app's database file).
- The Settings page keeps the "Server" section for the machine and gets an "Applications" section with service name, port and domain for each app.
- Pre-production: the settings file is not migrated. An old `settings.json` without the new shape is replaced by the defaults (the owner re-enters the server once).

### Sidebar and pages

```
Noxy Deploy
  MediaPlayer
    Server
    PC app
    Phone app
  Magpie
    Server
    PC app
  ─────────
  Settings
```

Routes: `mediaplayer/server`, `mediaplayer/pc`, `mediaplayer/phone`, `magpie/server`, `magpie/pc`, `settings`. A page names its target; pages only compose components, as now. The page header says which application it is.

### Targets and steps

- `ServerTarget(app, …)` and `PcTarget(app, …)` take the app; their actions, labels and statuses say "Magpie server" and so on. The Update, Restart, Logs and Set up plans are unchanged in order.
- `DatabaseUpdateStep`, `PublishAppStep`, `UploadAppStep`, `MakeExecutableStep`, `PublishPcAppStep`, `MakeInstallerStep` and `PcBuild` read the file and folder names from the app. The **migration project** differs: `dotnet ef` runs with Magpie's
  `ServerPersistence` and API.
- One run at a time is app-wide, not per application.

### Set up and Caddy

The secrets file, folders, service unit and "kept if it exists" rule are the MediaPlayer's, with the app's names. Packages: the app's list (ffmpeg for MediaPlayer, nothing for Magpie; Caddy when a domain is set).

Caddy is the one place the two apps can step on each other: the script writes `/etc/caddy/Caddyfile` whole, with one domain. Two domains on one Pi need two blocks. My call: the Caddyfile is written once as `import /etc/caddy/conf.d/*.caddy`, and each app's
HTTPS part
writes only its own `/etc/caddy/conf.d/<service>.caddy` and reloads Caddy. Running the MediaPlayer's HTTPS part on a Pi set up before this change rewrites the main Caddyfile to the import form and creates the MediaPlayer's own file with the same domain, so it
keeps working.

### Magpie installer

New `Noxy.NET.PoE2ItemFilter/deploy/installer/Magpie.iss`, copied from `NoxyPlayer.iss` with its own `AppId` (a new GUID, never changed after the first release), the name Magpie, the exe `Magpie.exe` and per-user install without admin rights.

## Tests

Unit, in `Noxy.NET.Test.UnitTest/Shared/Deploy/`, with the existing fakes:

- The MediaPlayer's plans, steps and setup script come out as before (the existing tests, adjusted only for the new constructor argument).
- The Magpie update has the same order (stop, publish, upload, `chmod`, backup, download, migrate, upload database, delete write-ahead files, start) with Magpie's paths, service and database file, and a failed migration still uploads nothing.
- The Magpie setup script has no ffmpeg and no media folder, uses its own service, folders and port, and an existing secrets file is kept.
- The two apps' setup scripts share no path, service or file name; the HTTPS part writes only `conf.d/<service>.caddy`.
- `dotnet ef` is given Magpie's `ServerPersistence` and API; the PC build and installer use Magpie's names.
- Routes and sidebar entries per app; the settings round trip with two applications.

By hand: Update, Restart, Logs and Set up of Magpie on the Pi, MediaPlayer unaffected; Build and install of the Magpie PC app; the Magpie installer run once.

## To check while building

- That Magpie's API needs no folder like the MediaPlayer's media folder and takes the same environment keys (`Authentication__Secret`, `Registration__SetupKey`, `ConnectionStrings__Database`). Its `appsettings.json` has no `Storage` section, which suggests it
  needs none; confirm against the API's configuration classes.
- That `dotnet msbuild -getProperty:ApplicationDisplayVersion` and the output name `Magpie.exe` hold for the Magpie project (its `AssemblyName` is `Magpie`).

## Left to the builder

Names of the new types and files, how the sidebar groups are drawn, the text of the new `AppTexts`, and the order of the work (suggested: `DeployApp` and the generalisation with MediaPlayer's tests green first, then Magpie's server, then its installer and PC
target, then the Caddy change).

## Built

Compile-checked and unit-tested (5672 of 5673 pass; the one failure is the MediaPlayer's `ParameterRuleTest`, which failed before this work). The look is unchecked, and nothing has run against the Pi.

- `DeployApp` (Core) describes the two apps; `DeployContext.App` (default MediaPlayer) and `ServerSettings.App` carry it, so the steps, `RepoPaths`, `SetupScript` and `PcBuild` read their names from it. The MediaPlayer's tests are unchanged in meaning.
- Settings (revised after the first look): every app has its own server, so Magpie need not be on the MediaPlayer's machine. `DeploySettings.ServerMap` holds a `ServerSettings` per app key (address, user, runtime, memory, domain, service, port, `Login` name,
  `HostKeySha256`); `ServerFor(app)` gives it (defaults when there is none yet) and `WithServer(app, server)` replaces it. `LoginList` is the credentials manager (name plus SSH key file; no passwords); a server names its login and `KeyFileFor(app)` resolves
  it. `FolderMap` holds `AppFolders` (install, installer output, APK output) per app. The old settings file is not migrated. `DeployWorkspace` keeps one SSH session per app, made again only when that app's address, user, key file or host key changes; the host
  key is saved on that app's server.
- Setup script: packages come from the app (none for Magpie), the media folder and `Storage__RootPath` only for the MediaPlayer, the unit's description and `ExecStart` from the app. HTTPS writes the main Caddyfile as `import /etc/caddy/conf.d/*.caddy` and each
  app's own `/etc/caddy/conf.d/<service>.caddy`.
- Targets: plan names end with the app (`Upgrade the server (Magpie)`), so the tabs of the Runs page tell the two apart. The packages option appears only when the app has packages or there is a domain.
- UI: routes `mediaplayer/server|pc|phone` and `magpie/server|pc`; the sidebar has a group per app. The Server page starts with a Connection card (address, user, login, domain, service, Detect, Set up key login, host key); the port stays on the Set up card.
  Settings keeps only what is global: the Logins card and the local tools.
- PC app: "Build and install" has an install folder (default under the user's Programs folder); the installer runs silently in the background (`/VERYSILENT /DIR=...`), and the app is started when it is done. "Build the installer only" and the phone's "Build
  the APK only" have an output folder and copy the result there. The chosen folders are kept per app.
- `Noxy.NET.PoE2ItemFilter/deploy/installer/Magpie.iss` is new, with its own `AppId`.
- Checked in code: the filter API reads `Authentication`, `Registration` and `ForwardedHeaders` from the shared server library (the same keys the script writes) and has no `Storage` section, so it needs no media folder.
- Left: a Pi that was set up before this change gets its Caddyfile rewritten to the import form the first time the MediaPlayer's HTTPS part runs again (same domain, so it keeps working). Old routes `/server`, `/pc`, `/phone` are gone (pre-production).
- Changed afterwards: the logins (`LoginList`, the `Login` record, Manage logins, the Logins card) are gone. Each server keeps its own `KeyFile`, chosen on its Connection card. There is no default key: with none chosen the password is asked.