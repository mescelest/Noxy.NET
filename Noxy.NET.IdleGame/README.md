| `Accounts:Address`                                    | The game's app on the login server, ending in `/apps/idlegame` | `http://localhost:5194/apps/idlegame` in Development |
| `Accounts:Secret`                                     | The secret the login server has for the game  | empty |
| `Accounts:PublicAddress`                              | What the app is told, when it reaches the login server by another address | `Accounts:Address` |

Who may sign up and who has which role is set in Noxy Admin.# IdleGame (working name)

A small idle game. The server decides everything; the Windows app draws what it says. Design: `docs/specs/idlegame/`.

## Running it

Accounts are on the login server (`Noxy.NET.Accounts/README.md`): add the game there as an app with the key `idlegame` and a secret, and give the game server the same secret (kept outside the repository):

    dotnet user-secrets set "Accounts:Secret" "<the app's secret>" --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API

Create the database (again after a new migration):

    dotnet ef database update --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.ServerPersistence --startup-project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API

Then start the login server, the game server and the app:

    dotnet run --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API
    dotnet run --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.WindowsApp

The database is `Data/Noxy.NET.IdleGame.sqlite`. The app signs in with the screen it shares with the media player (`Shared/Noxy.NET.Shared.Client`); the server field starts with `http://localhost:5193`.

## Deploying it

In Noxy Deploy, under "Idle game", open **Server**, give the machine's address and user, and install the server. It runs as the service `idlegame` on port 5002. Then, on the app's sign-in screen, enter `http://<address>:5002`, or `https://<domain>` when a
domain is set. **PC app** builds the installer.

Until the deploy tool writes them (plan 3, task 9), add `Accounts__Address` and `Accounts__Secret` to the env file by hand.

## Settings of the server

| Setting                                               | Meaning                                       | Default                                 |
|-------------------------------------------------------|-----------------------------------------------|-----------------------------------------|
| `Game:BuildingCycleSeconds`, `Game:BuildingCycleGold` | The main building's own cycle                 | 10, 1                                   |
| `Game:WorkerCycleSeconds`, `Game:WorkerCycleGold`     | A worker's cycle                              | 10, 1                                   |
| `Registration:Mode`                                   | `Closed`, `InviteOnly` or `Open`              | `Closed`; `Open` in Development         |
| `Registration:AdministratorEmailList`                 | Registration stays closed while this is empty | empty; `owner@localhost` in Development |

The mode `InviteOnly` has no way to make invites yet.

Sign in with Google uses the same registration as the other apps. The app copies `google.local.json` (the client secret, not in the repository) from the media player app's folder when it is built.
