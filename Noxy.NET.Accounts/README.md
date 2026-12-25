# Noxy Accounts

The login server: one account per person for all the services, with access given per app. It owns accounts, sign-in
(password and Google), tokens, roles, invites, access requests, bans and mail, and tells a service whether a token is good.

The media player, Magpie and idle game servers use it for all their accounts. See `docs/specs/shared/2026-12-24-login-server-design.md`.

## Settings

Set as environment variables (`__` between the parts), user secrets or `appsettings.json`.

| Setting                                     | What it is                                                                                                    |
|---------------------------------------------|---------------------------------------------------------------------------------------------------------------|
| `Authentication__Secret`                    | Required. Signs the tokens; at least 32 characters.                                                           |
| `Registration__AdministratorEmailList__0`   | The owner's address. With none, nobody can sign up anywhere.                                                  |
| `Registration__SetupKey`                    | Needed to create the owner's account with a password. Signing in with Google does not need it.                |
| `Apps__0__Key`                              | A service: `mediaplayer`, say. Only a-z, 0-9 and `-`. `accounts` is taken by the login server itself.        |
| `Apps__0__Name`                             | What mails call it.                                                                                           |
| `Apps__0__Secret`                           | At least 32 characters. The service and the login server prove themselves to each other with it.              |
| `Apps__0__Address`                          | Where the service is reached. Written in mails, and called to delete a person's data; without it that fails.  |
| `Mail__Host`, `Mail__Port`, `Mail__From`    | The SMTP account. All `Mail` settings empty means no mail is sent. Port 465 is TLS; any other needs STARTTLS. |
| `Mail__Username`, `Mail__Password`          | Put single quotes around the password in a shell or env file, so that its signs are taken as they are.        |
| `Google__ClientIdList__0`                   | The Google client IDs a sign-in may come from.                                                                |
| `ConnectionStrings__Database`               | The SQLite database. It is made and migrated at start.                                                        |

The next app is `Apps__1__...`, and so on.

An app starts `Closed`. Its Administrators set the sign-up mode and the default role.

## Running it in Development

```
dotnet user-secrets set "Authentication:Secret" "<32 characters or more>" --project Noxy.NET.Accounts/Noxy.NET.Accounts.API
dotnet user-secrets set "Registration:SetupKey" "<any key>" --project Noxy.NET.Accounts/Noxy.NET.Accounts.API
```

Then run `Noxy.NET.Accounts.API` from the IDE. It listens on `http://localhost:5194`, and the owner is `owner@localhost`.
Add apps the same way (`Apps:0:Key` and so on).

## Routes

Everything is under `/apps/{key}/`, and a token from one app is refused under another.

- `Auth/` sign-up, sign-in, Google, refresh, status, sign-up mode
- `Access`, `Access/Request`, `Access/Redeem`
- `Invites`
- `Users`, `Requests`, `Roles`, `Settings`
- `Token` for the service itself: header `X-App-Secret`, and the person's token as `Authorization: Bearer`
- `/apps/accounts/Accounts` for the owner: ban, unban, delete

Each service answers `DELETE {Address}/AccountData/{userID}`, checking `X-App-Secret`, with a success status once the
person's data is gone.

## Deploying

The deploy tool has the login server under **Accounts → Server** (service `accounts`, port 5003). Setup writes the env file with the secret, the setup key and the owner's email. Add by hand, then restart the service:

```
Apps__0__Key=mediaplayer
Apps__0__Name=Media player
Apps__0__Secret=<at least 32 characters>
Apps__0__Address=https://music.example.com
```

and the mail settings (`Mail__*`), if invites are to be mailed. The keys are `mediaplayer`, `magpie` and `idlegame`, and each secret is the `Accounts__Secret` in that service's env file.

Each service that was deployed before it used the login server keeps its old env file: add `Accounts__Address` and `Accounts__Secret` to it by hand.

## Noxy Admin

`Noxy.NET.Accounts.WindowsApp` is the admin app. It is run from the repository (`dotnet run --project Noxy.NET.Accounts/Noxy.NET.Accounts.WindowsApp`); it has no installer. Each tab signs in to one service. Type a service's address, such as `https://music.example.com`, or the login server's own address for the owner's tab.
