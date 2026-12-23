# IdleGame (working name)

A small idle game. The server decides everything; the Windows app draws what it says. Design: `docs/specs/idlegame/`.

## Running it

Once, give the server a secret to sign its tokens with (kept outside the repository):

    dotnet user-secrets set "Authentication:Secret" "<48 random characters>" --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API

Create the database (again after a new migration):

    dotnet ef database update --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.ServerPersistence --startup-project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API

To own the server, set your address and a setup key the same way (`Registration:AdministratorEmailList:0`, `Registration:SetupKey`), and give the setup key when you create that account.

Then start the server, and the app:

    dotnet run --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API
    dotnet run --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.WindowsApp

The database is `Data/Noxy.NET.IdleGame.sqlite`. The app signs in with the screen it shares with the media player (`Shared/Noxy.NET.Shared.Client`); the server field starts with `http://localhost:5193`.

## Settings of the server

| Setting                                               | Meaning                                       | Default                                 |
|-------------------------------------------------------|-----------------------------------------------|-----------------------------------------|
| `Game:BuildingCycleSeconds`, `Game:BuildingCycleGold` | The main building's own cycle                 | 10, 1                                   |
| `Game:WorkerCycleSeconds`, `Game:WorkerCycleGold`     | A worker's cycle                              | 10, 1                                   |
| `Registration:Mode`                                   | `Closed`, `InviteOnly` or `Open`              | `Closed`; `Open` in Development         |
| `Registration:AdministratorEmailList`                 | Registration stays closed while this is empty | empty; `owner@localhost` in Development |

The mode `InviteOnly` has no way to make invites yet.

Sign in with Google uses the same registration as the other apps. The app copies `google.local.json` (the client secret, not in the repository) from the media player app's folder when it is built.
