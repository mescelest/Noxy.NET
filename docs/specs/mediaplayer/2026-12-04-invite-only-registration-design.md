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

## Non-goals

- Sending email (the server cannot send any today). No email verification, no emailed invites.
- Disabling or deleting accounts (a possible later `ManageUsers` right).
- Changing sign-in, refresh or token handling for existing accounts.

## Anti-goals

- A stranger who knows the owner's email address must not be able to become super admin by registering it first.
- Removing a super admin from the config must actually remove their power.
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

The rest had one sensible shape: super admin derived from config rather than stored; one `[Flags]` rights enum; roles as data (a role holds a rights mask, a user has one role) instead of rights directly on the user, so one change to a role updates everyone who
holds it; rights read from the database on each admin request rather than put in the JWT, so a change applies immediately. Verification of super admins without email was chosen as a setup key, with Google sign-in as an alternative (see below). A one-time code
in the server log was considered and dropped as more moving parts.

## Design

### Config (bootstrap only)

- `SuperAdminEmails`: a list of emails. Most servers will have one.
- `SetupKey`: a secret that proves ownership when a super admin registers with a password.

### Registration mode (database)

A single stored setting with the values Open, Invite only and Closed. **If no value has been saved the mode is Closed**, and so is a server with no `SuperAdminEmails` (nobody can ever be admin, so nothing opens by itself).

### Rights

Rights are a `[Flags]` enum, stored as an integer. Users do not hold rights directly. **A role holds a set of rights, and a user has at most one role.** Roles are data, created and edited by the owner in the admin pages; there are no built-in roles. A user
with no role has no rights, which is the default for new sign-ups.

Initial rights:

| Right           | Allows                                               |
|-----------------|------------------------------------------------------|
| `ManageInvites` | Create and revoke invite codes                       |
| `ManageRoles`   | Create and delete roles, and assign a role to a user |
| `ManageRights`  | Change which rights a role contains                  |

A later `ManageUsers` right (disable or delete accounts) fits in without a redesign.

**Super admin is derived, not stored, and sits outside roles.** A user whose email is in `SuperAdminEmails` holds every right, evaluated whenever rights are checked, and only while that account's email is verified (see "Proving the owner"). Removing the email
from config demotes them on the next request. A role never grants or removes super admin, and a super admin's role (if any) is ignored.

Rules for roles and rights:

- A role can only contain rights its editor holds themselves.
- You cannot edit the role you hold, and you cannot assign yourself a role.
- You can only assign a role whose rights are all within your own.
- Deleting a role that still has users is refused until those users are moved to another role or none.

Admin endpoints each carry an authorization policy that requires one right, except changing the registration mode, which requires super admin (config-derived, verified email). The check loads the user's current role and its rights from the database on every
request. It is not read from the token.

### The gate (shared by both sign-up doors)

One shared check, used by `HandlerAuthenticationSignUp` and by the account-creating branch of `HandlerAuthenticationSignInGoogle` (where `existing is null`). It decides whether a new account may be created:

- **Open:** allowed.
- **Invite only:** allowed only with a valid invite code. The code is consumed in the same transaction as account creation.
- **Closed:** refused.
- **Super-admin email:** exempt from the mode and the invite. It must instead prove ownership (below).

Linking Google to an existing verified account is not account creation and is not gated.

The sign-up request gains an optional invite code. For the Google endpoint, the code travels with the ID token request. The sign-up screens gain a code field.

### Proving the owner

Email sign-up does not verify addresses, so someone who knows an owner's address could register it first. Chosen defences:

- Signing up with a super-admin email by password requires the `SetupKey`. A correct key marks that account's email as verified (the key is the proof of ownership).
- Signing in with Google needs no key, because Google has verified the address.
- An account's super-admin power applies only while its email is verified.

If email sending is added later, ordinary email verification can replace the setup key. Nothing else in this design changes.

### Invites

A table of invites with: a hash of the code (the code works like a password, so only the hash is stored; show the code once, at creation), creator, created time, optional expiry, optional use limit, use count, optional bound email, and a revoked flag. A
bound-email invite only works when the registering address matches. A plain invite works for whoever holds the code. Codes are shared by hand by the owner (message, in person); the server does not send them.

### Admin endpoints (server part)

- Create, list and revoke invites (`ManageInvites`).
- Read and change the registration mode. **Changing it is for super admins only** (a dedicated super-admin policy, not a right, so no role can ever hold it). Reading the mode itself must be possible without rights, because the sign-up screen needs to know
  whether to show a code field.
- Create and delete roles, and assign a role to a user (`ManageRoles`).
- Change the rights of a role (`ManageRights`).
- List users with their roles, and list roles with their rights (either right, since both need to see them).

## Build order

1. **Server:** config, rights, the shared gate, invites, admin endpoints, tests. This closes the open door and is built first.
2. **App:** the invite-code field on the sign-up screens (with the server part, since sign-up breaks without it), then admin pages for invites, mode and rights.

## Left to the builder

- Table and column names, migration, hashing algorithm for invite codes, code format and length.
- Exact error types and messages. Sign-up failures should not reveal whether an email is a super-admin address or whether a code existed but was expired versus wrong, beyond what the user needs.
- Constant-time comparison for the setup key.
- Making invite consumption safe under concurrent sign-ups (two people using the last use of a code).
- An existing account that already registered a super-admin email without the key (unverified) gets no super-admin power. How such an owner recovers (for example by using Google sign-in, or by an account reset) is not decided, and can wait until it matters.

## My calls (not stated by you, check these)

- Default mode is Closed, and a server with no super-admin config stays Closed.
- Rights (through the user's role) are read from the database on each request instead of from the JWT.
- A correct setup key marks the email as verified.
- Assigning a role to a user falls under `ManageRoles` (no separate assign right).
- One role per user, no built-in roles, and a role in use cannot be deleted.
- The three initial rights and their names, and the rules for roles and rights.
- Invite codes are stored hashed and shown once.
- Reading the registration mode needs no rights.
