# Noxy Accounts, a login server, and Noxy Admin (stage 2 of accounts and mail)

## Why

One person should have one account for all the services (media player, Magpie, idle game), managed in one place that is not
part of the apps. Having an account must not by itself open every service.

## Goals

- A login server, "Noxy Accounts", owns accounts, sign-in (password and Google), tokens, roles, invites, sign-up and mail.
- The services have no accounts of their own. They ask the login server whether a token is good and what it may do.
- "Noxy Admin", a small Windows app, manages users and roles for every service.
- The admin screens leave the media player (Windows and phone), and the sign-up mode leaves Magpie. Invite screens stay.

## Non-goals

- Password reset (stage 3) and email verification (stage 4); both are later built on the login server.
- Creating an account in Noxy Admin, or inviting from it.
- An invite screen in the idle game.
- A phone or web version of Noxy Admin.
- Signing in once and being signed in to the other apps too: it is one account, not one session.

## Constraints

Pre-production: no migration and no compatibility paths. Accounts start empty on the login server. What existing accounts own
on the services (music, filter libraries, games) does not carry over to the new accounts.

## Approaches

- **A login server the services ask (picked).** One account everywhere. Costs: whoever hosts a service also runs the login
  server, and while it is down nobody gets in.
- **The same accounts code inside each server.** Each service runs alone, but a person has a separate account on each.
- **Tokens the services verify by themselves with a public key.** No call per request and it survives a short outage, but a
  removed person keeps access until the token expires.

## Design

### Roles and access

- Each service is an app on the login server. Every app has two built-in roles, **User** and **Administrator**, and can have
  more that are made in Noxy Admin. User is the basic role: it cannot be deleted, renamed or given rights.
- A role in an app is what lets a person into it. No role, no access. A person has at most one role per app.
- The rights a role can hold are invite, manage users and manage roles. Manage users covers giving and taking away roles and
  deleting a person's data in that app. Rights count only within the role's app. A role cannot hold rights its editor lacks.
  User holds none; Administrator holds all.
- The **owner** is set on the login server (administrator email list and setup key, moved there from the services). The owner
  is Administrator in every app and cannot be changed from any app.
- Only the owner gives or takes away the Administrator role. (My call.)
- A **ban** is on the whole account: a banned person cannot sign in to any app, and nothing is lost. Because it reaches every
  app, only the owner bans, lifts a ban, or deletes an account. (My call.)
- Keeping someone out of one app is taking their role there away. There is no separate ban for one app.

### Getting an account

- Each app has its own sign-up mode: `Closed` (until set), `InviteOnly` or `Open`. Changed by that app's Administrators.
- Signing up in an app gives an account and that app's default role. The default is User until another role is chosen, and
  there is always one: a new sign-up can always use the app. A role that is the default cannot be deleted.
- An invite is for one app and gives its default role. Inviting an address that already has an account gives the role at once,
  and the mail says they now have access. (My call.)
- Signing in to an app without a role there shows **"You have no access to this app"** with a button to request it. Every app
  has this screen.
- In an `Open` app, someone who has never had a role there is given the default role at once. Someone whose role was taken
  away is not, and has to request it. (My call.)
- A request is answered in Noxy Admin by someone who may manage users: give a role, or dismiss it. One request can be waiting
  per person and app; after it is dismissed they can ask again. With mail set up, the person is mailed when access is given. (My call.)

### How a service checks who is calling

- People type the service's address in the app, as today. The service tells the app where its login server is. (My call.)
- A sign-in is for one app: its token is no use at another service. (My call.)
- The service asks the login server about a token and remembers the answer for 30 seconds. The answer holds who it is and
  what their role in this app allows, or that the token is no good.
- The login server only answers services it knows. (My call.)
- With the login server unreachable, requests are refused once the remembered answer runs out. What is already downloaded to
  the phone still plays.

### Deleting

- Nothing is deleted without a person choosing it. There is no timer: today's automatic hard removal goes away.
- Taking away a role keeps the person's data in that app. Noxy Admin offers, then or later, to delete it.
- Deleting an account for good deletes their data in every app, after saying so.
- If a service cannot be reached, deleting its data fails and says so; it is never reported done when it is not.

| Service      | A person's data                                                           |
|--------------|---------------------------------------------------------------------------|
| Media player | What a hard removal deletes today.                                        |
| Magpie       | Their library, their publications and their publisher profile. (My call.) |
| Idle game    | Their game.                                                               |

### Noxy Admin

```
[ music.celest.dk ] [ magpie.celest.dk ] [ + ]
+------------+----------------------------------+
| Users      |                                  |
| Roles      |   the signed-in service's screen |
| Settings   |                                  |
+------------+----------------------------------+
```

- It works like a browser's tabs. It starts with one new tab, which asks for a service's address, email and password, or
  Google. A sign-in that works turns the tab into that service's administration. There is no list of services.
- Several tabs can be signed in at once. They reopen signed in at the next start; closing a tab signs it out. (My call.)
- A tab shows only what the person's role in that service allows. Someone whose role allows nothing there is told so.
- No sign-up; a Google sign-in creates an account only for the owner's address, so that a new server can be set up. (My call.)
- **Users:** the people with a role or with data in this service: email and role; give, change and take away the role, and
  delete their data. Waiting requests are listed first. Someone with an account but not yet in this service is added by
  typing their email.
- **Roles:** this service's roles.
- **Settings:** this service's sign-up mode and default role.
- The owner can also open a tab on the login server's own address: every account, to ban, lift a ban or delete. (My call.)
- It looks and behaves as the media player's admin screens do today.

### Mail

The invite mail of stage 1 moves to the login server, with its `Mail` settings. It names the app invited to.

### The services and their apps

- The media player, Magpie and idle game servers lose sign-in, sign-up, tokens, users, roles, invites and mail.
- Their apps sign in and sign up at the login server, and show the no-access screen. Invite screens stay and are shown to anyone who may invite to that app.
- The media player's genre suggestions switch moves to the ordinary settings, shown to its Administrators.

### Hosting

The login server is a fourth app in the deploy tool, with its own service and port. Its README says how to set it up and how a
service is pointed at it.

## Order

Three plans, each leaving everything working: the login server; then Noxy Admin against it; then the services and their apps
move over and lose their own accounts and admin screens.

## Left to the builder

Project and type names, the endpoints, how a service registers with the login server and proves who it is, how data deletion
reaches a service, the deploy port, and how much of the shared accounts code and the media player's admin components is moved
rather than rewritten. Noxy Admin has no installer yet. (My call.)

## Checked by hand

The deployed servers talking to each other, sign-in from each app, and the look of Noxy Admin and of the apps.

## Built (plan 1: the login server, 2026-12-25)

`Noxy.NET.Accounts.API` and `Noxy.NET.Accounts.ServerPersistence`; settings and routes are in `Noxy.NET.Accounts/README.md`.
The services moved over in plan 3.

For the plans to come:

- Every account route is under `/apps/{key}/`, so the existing client can take that as its base address. A token is refused
  (401) on another app's routes.
- A service asks `GET apps/{key}/Token` with its secret in `X-App-Secret` and the person's token as bearer. It gets
  `ResponseTokenCheck`; the 30 second memory of the answer is the service's to build.
- A service has to answer `DELETE {Address}/AccountData/{userID}`, check `X-App-Secret`, and succeed only when the data is
  gone. A redirect counts as failure.
- Inviting an address that has an account answers `IsGranted` with no code. Plan 3's invite screens have to show that.
- The login server itself is the app `accounts`; only the owner has access there.

Decided while building:

- Taking a role away also revokes that address's waiting invites to the app, so an old code cannot let them back in.
- Deleting an account bans it first. In each app where the data is deleted the role is taken away, so after a partial failure
  and an unban the person has no role there.
- Expired refresh tokens are not cleaned up yet; the services' cleanup job has no counterpart here.
- 5194 is the development port; the deploy tool uses 5003.

## Built (plan 2: Noxy Admin and the deploy entry, 2026-12-25)

`Noxy.NET.Accounts.Presentation` (tabs, sign-ins, calls, what each screen allows; tested) and `Noxy.NET.Accounts.WindowsApp`
(the screens). The deploy tool has the login server under Accounts → Server.

For plan 3:

- A service says where its accounts are by answering `AccountsAddress` in `Auth/Status`. Until then a tab needs the app's
  address on the login server typed in.
- A tab does not follow a plain http address named by a service that was reached over https.

Decided while building:

- A Google sign-in from Noxy Admin makes no account, except the owner's (`IsSignInOnly`).
- Closing a tab revokes its refresh token on the server (`POST Auth/SignOut`).
- The admin screens are written anew: no resizable or sortable columns, no "invited by", English texts only.

## Built (plan 3: the services on the login server, 2026-12-25)

The media player, Magpie and idle game servers have no accounts of their own. `AddLoginServerAuthentication()` in
`Shared.Server.Api` checks tokens with the login server; each service keeps a row per person (ID and email) for its data
to hang from, and answers `DELETE /AccountData/{userID}`. Invite screens call the login server.

Decided while building:

- A service is pointed at the login server by `Accounts:Address` (ending in `/apps/{key}`), `Accounts:Secret` and, when the
  apps reach it by another address, `Accounts:PublicAddress`.
- `GET apps/{key}/Token/{userID}` answers whether a person still has a way in. The media server asks it every 30 seconds for
  open hub connections and closes those that are refused; while the login server cannot be asked they stay open.
- The media player apps show what they hold until the login server has said no, so that downloaded songs play without it.
- The deploy tool writes `Accounts__Address` and a new `Accounts__Secret` into a service's new env file. The app is added on
  the login server by hand. An existing env file is kept as it is.
- No database is deleted: migrations drop the account tables, and what old accounts owned stays in the database unreachable.
