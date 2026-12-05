# Invite-only registration and admin rights

Status: design, approved in conversation 2026-12-04. Not built yet.

## Intent

The media player is meant to be shared as a general-purpose, self-hosted tool. Whoever runs a server (the owner) must control who can create an account. A family server on a public address should only admit the family, while a community server may stay open.
Today anyone who can reach the API can sign up, through `SignUp` (email and password) or through a first-time Google sign-in, and every new account uses the owner's hardware (a Raspberry Pi in the first deployment).

## Goals

- The owner chooses a registration mode: **Open**, **Invite only** or **Closed**.
- The mode applies to both ways of creating an account (email sign-up and first-time Google sign-in). Existing accounts always sign in, in every mode.
- In Invite-only mode an account is created only with a valid invite code.
- The owner is identified by server config, and owners can delegate chosen rights to other users through roles.
- A fresh server is never open by accident.
- Users with the right to see it get an admin panel, opened from a button in the header. Anyone allowed to invite gets an invite button next to it, which produces a code to hand to someone.
- It is always known who invited whom.

## Non-goals

- Sending email (the server cannot send any today). No email verification, no emailed invites. An email service is a likely later addition, and would also serve password reset and email verification; invites are designed so that it can send the code instead of
  the inviter doing so.
- Users deleting or disabling their own account (removal here is done by admins).
- Changing sign-in, refresh or token handling for existing accounts.

## Anti-goals

- A stranger who knows the owner's email address must not be able to become administrator by registering it first.
- Removing an administrator from the config must actually remove their power.
- The gate must not be bypassable by using the other sign-up door (Google versus email).

## Constraints

- No role or rights concept exists today. `EntityUser` has `Email`, `IsEmailVerified`, `PasswordHash` and `ExternalLoginList`. The JWT carries only `sub`, `email` and `jti`.
- Only Google sign-in marks an email as verified.
- Pre-production: no migration fallbacks or backfill for old data.
- Existing rate limiting (`ApiConstants.RateLimitPolicyAuth`) stays on the auth endpoints.

## Approaches

The one real fork was where the registration mode lives.

1. **Database, changed from the app (chosen).** Admins with `ManageRegistration` switch modes without touching the server. This matches the rights design.
2. **Config file only.** Simpler, but it makes the `ManageRegistration` right meaningless and means a restart for every change.

The rest had one sensible shape: administrator derived from config rather than stored; one `[Flags]` rights enum; roles as data (a role holds a rights mask, a user has one role) instead of rights directly on the user, so one change to a role updates everyone
who
holds it; rights read from the database on each admin request rather than put in the JWT, so a change applies immediately. Verification of administrators without email was chosen as a setup key, with Google sign-in as an alternative (see below). A one-time
code
in the server log was considered and dropped as more moving parts.

## Design

### Config (bootstrap only)

- `AdministratorEmails`: a list of emails. Most servers will have one.
- `SetupKey`: a secret that proves ownership when an administrator registers with a password.
- `SoftRemoveGracePeriod`: how long a soft removed account is kept before it is hard removed.
- `InviteExpiryMinutes`: the expiry choices an inviter can pick from, as a list of minutes. Default: 10, 60, 1440 and 10080 (10 minutes, 1 hour, 1 day, 7 days).
- `InviteExpiryDefaultMinutes`: which of those the invite form preselects. Default: 1440. It must be in the list.

### Registration mode (database)

A single stored setting with the values Open, Invite only and Closed. **If no value has been saved the mode is Closed**, and so is a server with no `AdministratorEmails` (nobody can ever be admin, so nothing opens by itself).

### Rights

Rights are a `[Flags]` enum, stored as an integer. Users do not hold rights directly. **A role holds a set of rights, and a user has at most one role.** Roles are data, created and edited by the owner in the admin pages; there are no built-in roles. A user
with no role has no rights. New sign-ups get the default role, if one is set (see "Default role"), otherwise no role.

Initial rights:

| Right           | Allows                                                                                  |
|-----------------|-----------------------------------------------------------------------------------------|
| `ManageInvites` | Create and revoke invite codes                                                          |
| `ManageUsers`   | See the users and their roles, change the role of other users, and set the default role |
| `ManageRoles`   | See the roles, create and delete them, and change which rights each role contains       |
| `RemoveUsers`   | Soft remove, restore and hard remove other users (see "Removing users")                 |

The order above is the order of the right list, and it is the order of the admin menu.

**Administrator is derived, not stored, and sits outside roles.** A user whose email is in `AdministratorEmails` holds every right, evaluated whenever rights are checked, and only while that account's email is verified (see "Proving the owner"). Removing the
email
from config demotes them on the next request. A role never grants or removes administrator, and an administrator's role (if any) is ignored.

Rules for roles and rights:

- A role can only contain rights its editor holds themselves.
- You cannot edit the role you hold, and you cannot assign yourself a role.
- You can only assign a role whose rights are all within your own.
- Deleting a role that still has users is refused until those users are moved to another role or none.

There is no right for seeing the admin panel. The panel is visible to anyone who holds at least one right, and it shows only the menu points that match the rights they hold (see "Admin panel and invite button"). So nobody can hold access to a panel they can do
nothing in.

### Removing users

An account is in one of three states: **active**, **soft removed** or **hard removed**. Both removals keep the user row with its email and a ban flag, so the person can never sign in or sign up again with that email or the same Google login.

- **Soft remove** (grace period). The user cannot sign in and every session stops working on the next request. Their data stays. After the grace period the account is hard removed automatically. The period is a system-defined config value
  (`SoftRemoveGracePeriod`). Until then, anyone with `RemoveUsers` can restore the account, which makes it active again with its data.
- **Hard remove.** The user's data is deleted at once, and so are the password hash, refresh tokens and everything else that is personal. What stays is the row with the email, the external login ids and the ban flag, plus the invite records, so the invite tree
  stays whole. A hard removed account cannot be restored.

Rules:

- You cannot remove yourself, and you cannot remove an administrator.
- Beyond that there is no limit on whom you may remove: `RemoveUsers` is a right the owner hands out with care, so a holder can remove any user except themselves and administrators.
- The state is checked from the database on each request, like rights, so a removal takes effect at once even while an access token is still valid. Refresh tokens are revoked at removal.
- Sign-up by email or first-time Google sign-in with a banned email or login is refused in every mode. Linking Google to a banned account is refused too.
- A removed user's unused invites are revoked. Accounts they invited are untouched.

### Default role

A stored setting names the role that new accounts get at sign-up. If none is set, new accounts get no role (the earlier default). It applies to both sign-up doors and to every mode, but not to administrators, whose role is ignored anyway. It does not change
existing accounts.

Changing the default role needs `ManageUsers` (it is about which role people get, not about what a role contains), and follows the same rule as assigning a role: you can only pick a role whose rights are all within your own, because everyone who signs up
afterwards receives those rights. The default role cannot be deleted while it is the default.
Changing the registration mode stays administrator only.

Admin endpoints each carry an authorization policy that requires one right, except changing the registration mode, which requires administrator (config-derived, verified email). The check loads the user's current role and its rights from the database on every
request. It is not read from the token.

### The gate (shared by both sign-up doors)

One shared check, used by `HandlerAuthenticationSignUp` and by the account-creating branch of `HandlerAuthenticationSignInGoogle` (where `existing is null`). It decides whether a new account may be created:

- **Open:** allowed.
- **Invite only:** allowed only with a valid invite code. The code is consumed in the same transaction as account creation.
- **Closed:** refused.
- **Administrator email:** exempt from the mode and the invite. It must instead prove ownership (below).

Linking Google to an existing verified account is not account creation and is not gated.

The sign-up request gains an optional invite code. For the Google endpoint, the code travels with the ID token request. The sign-up form itself does not change: in Invite-only mode the app adds a step (see "Invite step at sign-up").

#### Invite step at sign-up

When the registration mode is Invite only (read from the public mode endpoint) and the user tries to sign up, by email or with Google, the app shows a dialog asking for the invite code before the request is sent. The same dialog appears if the server answers
that an invite is needed (the mode may have changed). If the code is wrong, expired, revoked or for another email, the dialog says so without revealing which, and lets the user try again. With Google the app cannot know beforehand whether the sign-in will
create an account, since one button serves both sign-in and sign-up. So it signs in with Google first, and the dialog opens only when the server answers that an invite is needed, which only happens when an account would be created. The retry reuses the same
Google token. If the user closes the dialog without a working code, the login is rejected: no account is created, the token is dropped, and the user stays on the sign-in screen. Existing accounts never see the dialog. In Open mode no dialog appears, and in
Closed mode sign-up says registration is closed.

### Proving the owner

Email sign-up does not verify addresses, so someone who knows an owner's address could register it first. Chosen defences:

- Signing up with an administrator email by password requires the `SetupKey`. A correct key marks that account's email as verified (the key is the proof of ownership).
- Signing in with Google needs no key, because Google has verified the address.
- An account's administrator power applies only while its email is verified.

If email sending is added later, ordinary email verification can replace the setup key. Nothing else in this design changes.

### Invites

An invite is made for one email address. The inviter enters the address, and the server makes a code that works only for that address, once, and only until it expires. A table of invites holds: a hash of the code (the code works like a password, so only the
hash is stored; show the code once, at creation), the bound email, creator, created time, expiry, the account that used it (empty until used), and a revoked flag. A code works only when the registering address matches the bound email, whether it signs up by
email or with Google (the Google address). The inviter passes the code on by hand (message, in person); the server does not send it. If an email service is added later, it can send the code to the address directly.

The inviter picks the expiry when creating the invite, but only from the choices the server config allows (`InviteExpiryMinutes`); the server refuses any other value. The app asks the server for the choices and the preselected default, so it does not hard-code
them. There are no use limits and no codes that work for anyone: each code is for one person.

### Who invited whom

Every invite stores its creator, and an account created with an invite stores which invite it used. The inviter of any account is therefore the creator of the invite it used, and the Users list in the admin panel shows an "invited by" column for each account.
Accounts created in Open mode, by an administrator, or before this feature have no inviter.

A permanent code per user was considered and rejected: codes are stored hashed and shown once, so a user's code could never be shown again; a leaked code could not be revoked without breaking all future invites from that user; and per-invite expiry and bound
email would need a second mechanism. Tracking works per user anyway, because every invite knows its creator. The invites page lists each invite of the user with its email, status (waiting, used, expired, revoked) and when it expires.

### Admin panel and invite button (app part)

Two icon buttons in the header, next to the online status. The admin panel button goes to a page (a sidebar with one menu point selected); the invite button goes to the invites page (see `2026-12-04-invites-page-design.md`), and a press there goes back.

- **Admin panel button.** Visible only to users who hold at least one right that has a page in the panel (`ManageUsers`, `RemoveUsers` or `ManageRoles`; always for administrators). `ManageInvites` is not a right inside the panel (invites have a page of their
  own,
  below), so it never shows the panel; only a right with a menu point in the panel does. Clicking the button goes to the admin page. The page has a sidebar, in the style of the Organise page, with the user's info at the top (who they are and their role, or
  "administrator") and below it a list of menu points. The menu points follow the rights the user holds, and a point the user has no right for is not shown. The page opens on the first menu point, in the right list order, that the user holds.
  - **Users** (`ManageUsers` or `RemoveUsers`): the users, their roles and their state (active, soft removed with the date it will be deleted, or hard removed). `ManageUsers` adds changing the role of another user and the default role. `RemoveUsers` adds soft
    remove, restore and hard remove.
  - **Roles** (`ManageRoles`): the roles; create and delete a role; choose which rights a role may use.
  - **Registration** (administrators only): the registration mode.
- **Invite button.** Visible only to users who hold `ManageInvites`, and only while the registration mode is Invite only (hidden in Open and Closed, where no code is needed or accepted). It opens the invites page. Invites have no menu point in the admin
  panel; the button is the only way in.

**Invites page.** `/invites`, described in `2026-12-04-invites-page-design.md`: a table of the invites of the user (email, status, expires; search by email and sort) with a context menu per row (Copy, Revoke), and the invite form in the column beside it.
Adding an invite means entering an email and choosing an expiry from the server's choices (shown as 10 minutes, 1 hour, 1 day, 7 days and so on, with the server's default preselected). The server keeps only the hash of the code, so the app keeps the codes of
the invites made in this run in memory and offers Copy for those; for any other invite Copy is disabled. A waiting invite can be revoked. The page lists only the invites of the user.

The app learns its own rights from a "my rights" endpoint (not from the token, see Rights) and re-reads it after sign-in and when rights may have changed. The server enforces every right regardless of what the app shows.

### Admin endpoints (server part)

- Create, list and revoke invites (`ManageInvites`).
- Read and change the registration mode. **Changing it is for administrators only** (a dedicated administrator policy, not a right, so no role can ever hold it). Reading the mode itself must be possible without rights, because the sign-up screen needs to know
  whether to show a code field.
- List users with their roles and state (`ManageUsers` or `RemoveUsers`), and assign another user's role (`ManageUsers`).
- Soft remove, restore and hard remove a user (`RemoveUsers`).
- Create and delete roles, and change the rights of a role (`ManageRoles`).
- List roles with their rights (`ManageRoles`; also readable with `ManageUsers`, which needs the list to pick a role from).
- Read the invite expiry choices and the default (`ManageInvites`).
- List invites with email, creator, status and the account that used it (`ManageInvites`). The Users list also carries each user's inviter.
- Read and change the default role (`ManageUsers`, within your own rights).
- Read the caller's own rights (any signed-in user), for the header buttons.

## Build order

1. **Server:** config, rights, the shared gate, invites, admin endpoints, tests. This closes the open door and is built first.
2. **App:** the invite step (code dialog) at sign-up (with the server part, since sign-up breaks without it), then the header buttons, the invites page and the admin panel with its sections.

## Left to the builder

- What counts as a user's data and how each part is deleted (library entries, playlists, uploaded files on disk, sync records), and the background job that hard removes accounts when the grace period ends. Deleting must also be safe if it fails halfway
  (retry).

- Table and column names, migration, hashing algorithm for invite codes, code format and length.
- Exact error types and messages. Sign-up failures should not reveal whether an email is an administrator address or whether a code existed but was expired versus wrong, beyond what the user needs.
- Constant-time comparison for the setup key.
- Making invite consumption safe under concurrent sign-ups (the same code used by two sign-ups at once).
- An existing account that already registered an administrator email without the key (unverified) gets no administrator power. How such an owner recovers (for example by using Google sign-in, or by an account reset) is not decided, and can wait until it
  matters.

## My calls (not stated by you, check these)

- Default mode is Closed, and a server with no administrator config stays Closed.
- Rights (through the user's role) are read from the database on each request instead of from the JWT.
- A correct setup key marks the email as verified.
- `ManageUsers` is about users and their roles (see, change, default role). `ManageRoles` is about roles and their contents (see, create, delete, edit rights).
- One right, `RemoveUsers`, covers soft remove, restore and hard remove. Hard remove cannot be undone, so you may want it as a separate right.
- Removal rules (see "Removing users"): you cannot remove yourself or an administrator; otherwise anyone can be removed by a holder of the right.
- The grace period is a server config value with a default of 30 days.
- The admin menu order is the right list order (users, roles, then registration for administrators).
- One role per user, no built-in roles, and a role in use cannot be deleted.
- The three initial rights and their names, and the rules for roles and rights.
- Invite codes are stored hashed and shown once.
- Reading the registration mode needs no rights.
- No separate right for the admin panel: it shows when you hold any right, with menu points per right.
- The default role is changed with `ManageUsers`, in the users menu point (limited to roles within your own rights), not administrator only, and the default role cannot be deleted while set. No default means no role.
- Creating a new account with a default role applies at account creation only, not to existing accounts.
- The invite button is for holders of `ManageInvites`, not for every user. A family server where everyone may invite sets that role as the default role, rather than adding a separate hidden setting (your decision).
- Invites are for one email, once, with an expiry chosen at creation from the server's configured choices (10 minutes, 1 hour, 1 day, 7 days by default, with 1 day preselected). The preselected default is a second config value, which you did not state. No use
  limits and no open codes.
- `ManageInvites` is not a panel right: it gives the invite button only, never the admin panel, and invites have no menu point in the panel (your decision).
- Invite creation on the invites page is limited to the Invite-only mode in the app only; the server does not enforce it.
- The "invite tree" is now an "invited by" column in the Users list.
- No permanent code per user. Each invite is its own code with a creator, and the account stores the invite it used, which answers "who invited whom".
- The invite button shows only in Invite-only mode (your decision), and creating invites through the server is not blocked by the mode, so invites made earlier or in another mode still work once the mode returns to Invite only.

## Built

Status: built on 2026-12-04, server first and then the app. The unit suite (4313 tests) and the integration suite (776) pass, and the App compiles without warnings; the screens below have not been driven by hand yet (there is no way to run the MAUI GUI from
the command line).

Server: see the design above; nothing differs except that `ResponseMyRights` carries the email and the role name but no user ID, so the app tells the signed-in user's row and role apart by email and by role name.

App:

- **Calls.** `IAdminService` (over `IApiClient` and `IAuthApiClient`) holds every admin call; `ApiException.Code` carries the error code of the server, and `SignUpFailure` turns it into what the screen does.
- **Rights.** `FeatureRightsState` (rights, email, role name, registration mode) is read after sign-in, when the admin page opens and after the mode is changed; it is cleared on sign-out and kept while only offline. `ShowAdminButton` and `ShowInviteButton`
  come from it.
- **Invite step.** `InviteCodeDialog` serves the invite and the setup key. Invite-only asks for the code before sending. Open and Closed send the sign-up as it is (a fresh server is Closed and the owner must still be able to sign up with the setup key; the
  server answers `registration-closed` for anyone else). Google signs in first and opens the dialog only on `invite-required`, then retries with the same ID token (`ISessionService.SignInWithGoogle(inviteCode)`); closing the dialog calls
  `DiscardGoogleSignIn()` and shows "Sign-in cancelled".
- **Header.** `HeaderRightsButtons`: admin panel button (`ManageUsers`, `ManageRoles`, `RemoveUsers` or administrator) and invite button (`ManageInvites` or administrator, Invite-only mode only). The invite button opens the invites page (`/invites`, see
  `2026-12-04-invites-page-design.md`); it was a dialog (`InviteDialog`) at first.
- **Admin page.** `/admin` and `/admin/{section}` in the `OrganiseLayout` of the organiser (menu on the right, hidden with `OrganiseSideToggle`; in a compact window only one of it and the app sidebar is open), `AdminSidebar` (the role of the user, small, on
  top; not the email), `AdminSectionHost`. The menu follows `AdminSection.ListFor`; `/admin` opens on the first point the user holds, an unknown or unheld point shows not found,
  and a user with no point is sent home. In a narrow window the menu comes below the content, as in the organiser.
- **Users.** Table like the other tables (`ResizableGrid` with `ColumnResizeHandle`; the widths of the role and the inviter are the user's, kept per device as `TableKindEnum.AdminUsers`, with the menu of the header putting them back): email, role (a select for
  callers with `ManageUsers`), state, invited by, state, and a row menu on a right click or the three dots (shown while the row is hovered) (soft remove, restore, hard remove; confirmation for the two removals). Roles are only read for
  callers with `ManageUsers`; a caller with only `RemoveUsers` sees the role names from the user list.
- **Sortable admin tables.** The users table sorts by email, role, inviter and state, and the roles table by name, rights (how many the role holds) and users, with the sort headers of the song tables. A click sorts ascending, then descending, then back to the
  server's order (`TableSort<TColumn>`, shared with the invites table; `AdminUserListModel.Sorted`, `AdminRoleModel.Sorted`). Role and inviter sort as the text the cell shows. The sort is kept while the page is open and is not saved; both tables start in the
  order the server sends.
- **Roles.** The same kind of table (`TableKindEnum.AdminRoles`: name, the rights as badges that are cut at the end of the column with a button that lists them all (`BadgeListCell`), the number of users) with a row menu: edit and delete, each disabled with its
  reason (the caller's own role cannot be edited, a role with users, the default role and the caller's own role cannot be deleted). A double click edits. "Add role" is a highlighted button in the header, as Upload is on the lyrics page; create and edit are in
  `AdminRoleDialog`, delete asks first.
- **Settings.** For callers with `ManageUsers`: the default role for new accounts, and for the administrator the registration mode (Closed, Invite only, Open) as a select that explains the chosen mode; both are saved on change, and a failed save toasts and
  puts the select back. Each point has its own `PageHeader` (with the toggle of the menu).

The word for an administrator on screen is "Administrator". Known edges: a second administrator email that signs up by password while the mode is Invite-only is first asked for an invite code it does not have (Google sign-in, or the setup key after a rejected
code,
are the ways around it). The users list shows a hard
removed account as "Hard removed".
