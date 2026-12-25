# Handover: trying the login server

## Where things stand (2026-12-25)

The media player, Magpie and the idle game use the login server (Noxy Accounts) for all accounts. All of it is committed.
Built and tested, but **no app screen has been looked at** and nothing has been run against a real server.

Design and what was built: `docs/specs/shared/2026-12-24-login-server-design.md`.

## Run it on this PC

All commands are run from the repository root.

### 1. Secrets

Make up one secret per service, each at least 32 characters. The login server and the service must get the **same** one.

```
$accounts = "Noxy.NET.Accounts/Noxy.NET.Accounts.API"
dotnet user-secrets set "Authentication:Secret" "<32+ characters>" --project $accounts
dotnet user-secrets set "Registration:SetupKey" "<any key you choose>" --project $accounts

dotnet user-secrets set "Apps:0:Key" "mediaplayer" --project $accounts
dotnet user-secrets set "Apps:0:Name" "Noxy Music" --project $accounts
dotnet user-secrets set "Apps:0:Secret" "<media secret>" --project $accounts
dotnet user-secrets set "Apps:0:Address" "http://localhost:5182" --project $accounts

dotnet user-secrets set "Apps:1:Key" "magpie" --project $accounts
dotnet user-secrets set "Apps:1:Name" "Magpie" --project $accounts
dotnet user-secrets set "Apps:1:Secret" "<magpie secret>" --project $accounts
dotnet user-secrets set "Apps:1:Address" "http://localhost:5183" --project $accounts

dotnet user-secrets set "Apps:2:Key" "idlegame" --project $accounts
dotnet user-secrets set "Apps:2:Name" "Noxy Idle" --project $accounts
dotnet user-secrets set "Apps:2:Secret" "<idle secret>" --project $accounts
dotnet user-secrets set "Apps:2:Address" "http://localhost:5193" --project $accounts

dotnet user-secrets set "Accounts:Secret" "<media secret>" --project Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.API
dotnet user-secrets set "Accounts:Secret" "<magpie secret>" --project Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.API
dotnet user-secrets set "Accounts:Secret" "<idle secret>" --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API
```

Google sign-in needs nothing more here: the client IDs are already in the login server's `appsettings.json`.

### 2. Service databases

The login server makes its own database when it starts. The services do not.

On 2026-12-25 `Data` held no service databases, only the login server's, so these make new ones. A database from before the
change would lose its old accounts.

```
dotnet ef database update --project Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Persistence --startup-project Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.API
dotnet ef database update --project Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.ServerPersistence --startup-project Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.API
dotnet ef database update --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.ServerPersistence --startup-project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API
```

`Data/Noxy.NET.Accounts.sqlite` is left over from the earlier trial. Delete it to start with no accounts.

### 3. Start

The login server first, each in its own terminal (or from the IDE):

```
dotnet run --project Noxy.NET.Accounts/Noxy.NET.Accounts.API                  # 5194
dotnet run --project Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.API            # 5182
dotnet run --project Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.API      # 5183
dotnet run --project Noxy.NET.IdleGame/Noxy.NET.IdleGame.API                  # 5193
```

You only need the login server and the one service you are trying.

### 4. Make your account

1. Start the media player or idle game app, not Magpie (it has nowhere to type the setup key), with
   `dotnet run --project Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp`. In its server field use `http://localhost:5182`.
2. Sign up as `owner@localhost` with a password. It then asks for the setup key. That account is the owner: administrator everywhere.
3. Start Noxy Admin for users, roles and who may sign up:
   `dotnet run --project Noxy.NET.Accounts/Noxy.NET.Accounts.WindowsApp`

An app starts **Closed** to new sign-ups. Change that in Noxy Admin, per app.

To use a Google account as the owner, set `Registration:AdministratorEmailList:0` on the login server to its address.

## Worth looking at

- Sign-in and sign-up in each app.
- The "You have no access to this app" screen: sign in as a second person who has no role.
- Invite screens (media player and Magpie), including inviting someone who already has an account.
- Settings → Server → genre suggestions, as the owner. It only shows when `GenreSource:Contact` is set on the media server.
- Phone: with the login server stopped, downloaded songs still play.
- Take a role away in Noxy Admin: the app should refuse within about 30 seconds.

## Deploying

1. In Noxy Deploy install **Accounts → Server** first, then add the `Apps__*` lines to `/etc/accounts.env` and restart it
   (`Noxy.NET.Accounts/README.md`).
2. A service already deployed keeps its old env file: add `Accounts__Address` and `Accounts__Secret` by hand.
3. Updating a service removes its old accounts. The database backup the tool makes is the only way back.

## If something fails

- A service does not start: its `Accounts:Secret` is missing or shorter than 32 characters.
- The app says the login server cannot be reached (503): the login server is not running, or the two secrets differ. The
  service's log says which.
- One unit test, `DownloadServiceTest.QueueMissing_AMediaFileAddedToTheLibraryLater_IsNotQueuedByARunningBulk`, failed
  once and passed five times after: it looks timing-dependent.
