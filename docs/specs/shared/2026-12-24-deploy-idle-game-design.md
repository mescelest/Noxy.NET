# Deploy tool: the idle game

Status: approved. Builds on `2026-12-21-deploy-item-filter-design.md`.

## Intent

The game has only been run against `localhost`. The owner wants to install and update its server from Noxy Deploy, to test against a real one. The app is run from the IDE for now; the installer is made in the same go so it is there later.

## Goals

- The game's **server** in Noxy Deploy: set up, update, restart, live log, start the database over.
- The game's **PC app**: build the installer, build and install.
- Its own service, port, folders, secrets file and database, on the same machine as the others or another one.

## Non-goals

- A phone app.
- Changes to the game's server or to what the MediaPlayer and Magpie deploys do.
- Invites for the game.

## Approaches

One sensible way: a third `DeployApp` next to the MediaPlayer's and Magpie's, which the targets, steps and setup script already read their names from. Writing targets of its own would repeat the update and database sequence.

## Design

| Fact                          | Value                                                        |
|-------------------------------|--------------------------------------------------------------|
| Key, name                     | `idlegame`, Idle game                                        |
| Project folder                | `Noxy.NET.IdleGame`                                          |
| API, persistence, Windows app | `Noxy.NET.IdleGame.API`, `.ServerPersistence`, `.WindowsApp` |
| Default service, port         | `idlegame`, 5002                                             |
| Database file                 | `Noxy.NET.IdleGame.sqlite`                                   |
| Server packages, media folder | none (Caddy when a domain is set)                            |
| Installer, setup file, exe    | `IdleGame.iss`, `IdleGame-Setup.exe`, `IdleGame.exe`         |

- Sidebar group "Idle game" with Server and PC app; routes `idlegame/server` and `idlegame/pc`.
- `Noxy.NET.Deploy/installers/IdleGame.iss`, made like `Magpie.iss`, with its own `AppId`.
- The game's Windows app gets `AssemblyName` `IdleGame`, so the exe has that name. The scoped stylesheet link in its `index.html` follows.

On the real server, `Registration__Mode` is left at `Closed`: the owner signs up with the administrator email and setup key.

## Tests

Unit, as for Magpie: the app's names and paths; the setup script has no ffmpeg or media folder, uses its own service, folders and port, and shares none of them with the other two apps.

By hand: set up and update on the server, sign in from the app run in the IDE with the server's address, build and run the installer.

## Built

Built on 2026-12-24 as designed: `DeployApp.IdleGame`, `installers/IdleGame.iss`, `AssemblyName` `IdleGame`, and the "Idle game" sidebar group.

- Checked: the unit suite (5882 pass) and Windows builds of the deploy tool and the game with no warnings.
- **Not checked:** nothing has run against a server, the installer has not been compiled or run, and the look of the sidebar and the game's styles after the rename are unchecked.
