# Plan 3: the services move to Noxy Accounts

Spec: `docs/specs/shared/2026-12-24-login-server-design.md`. Every task leaves the solution building and both test
projects passing. Nothing is committed; new files are `git add`ed.

## Choices

- **A service keeps a row per person** (ID and email, written the first time they are seen). Playlists, libraries and games
  keep their foreign keys. It is not an account: no password, role or ban.
- **A service is pointed at the login server** by `Accounts:Address` (ending in `/apps/{key}`) and `Accounts:Secret`.
  `Accounts:PublicAddress` is what apps are told, when it differs from the one the server uses.
- **Until a service has moved, the apps keep working against it:** a status answer without `AccountsAddress` means the
  service still holds its accounts. That fallback goes in task 8.
- **No database is deleted.** Migrations drop the account tables; shared content (songs, metadata, game content) stays.
  What old accounts owned is not carried over.
- Answers to a caller: 401 bad token, 403 with code `NoAccess` without a role, 503 when the login server cannot be asked
  and the 30 second memory has run out.

## Tasks

1. **Shared server.** In `Shared.Server.Api`: `AddLoginServerAuthentication()` (settings, an authentication handler over
   `GET {Address}/Token`, the 30 second memory, the claims `sub`, `email`, rights, administrator), the person-row hook,
   `MapAccountData(remover)` for `DELETE /AccountData/{userID}` checked against the secret, and `Auth/Status` with
   `AccountsAddress`. Tests against the real login server in process.
2. **Shared client.** Find the accounts address from the service's status (never http after https), sign in, sign up and
   refresh there, send everything else to the service. No-access screen with "Request access" and a code field. Offline
   stays signed in.
3. **Idle game**, server and app. Remover: their game.
4. **Magpie**, server and app. Remover: library, publications, publisher profile. The sign-up mode screen goes; invite
   screens call the login server and show `IsGranted`.
5. **Media player server.** Policies reduce to administrator. Remover: what a hard removal deletes today. The automatic
   hard removal, users, roles, invites and mail go. Genre suggestions becomes an ordinary administrator setting. The hub
   drops a connection whose token or role is gone.
6. **Media player Windows app.** Admin screens go; sign-in, no-access and invites as above.
7. **Media player Android app.** The same. Downloaded songs still play with the login server away.
8. **Remove what is unused** in `Shared.Server*`, `Shared` and `Shared.Client`, and the fallback of task 2.
9. **Deploy tool and READMEs.** Env files get `Accounts__*` in place of the secret, setup key and owner; spec gets
   "Built (plan 3)"; this plan is deleted.

## Progress (2026-12-25)

Tasks 1 to 3 are done. The idle game is on the login server; the media player and Magpie still hold their own accounts.

## Review focus

- A token for one app is refused by another service.
- Ban, role taken away and account deleted take effect within 30 seconds, on open hub connections too.
- A failed data deletion is never answered as success.
- `AccountData` is refused without the right secret.
