# Item filter server: foundation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A server that stores a logged-in user's library, with revisions, and a client that switches from the local library to the server one on login. This is build step 3 of the spec. It has no publishing, search, offline queue or invites between users' items: those are in the outline plan (`2026-12-15-filter-server-publish-sync-outline.md`).

**Architecture:** The item filter gets its **own host and its own accounts** (decided 2026-12-15). Accounts, tokens and invite-only registration move out of the media player into a new shared server library that both APIs use (decided 2026-12-15). The client keeps its `ILibraryStore`; a `RemoteLibraryStore` implements the same interface over HTTP, and a `LibraryStoreSwitch` picks local or remote by login state. Items are stored as rows (kind, ID, JSON, revision), not as one blob, so a later merge works on items.

**Tech Stack:** .NET 11, ASP.NET Core, EF Core with SQLite, Mediator, JWT, Fluxor, xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-15-library-and-server-design.md`
**Also binding for the move:** `docs/specs/mediaplayer/2026-11-15-authentication-design.md`, `2026-12-04-invite-only-registration-design.md`
**Depends on:** `docs/temp/plans/2026-12-15-filter-local-library.md` (built; its check in the running app is still open).

## Global Constraints

- Not logged in is the full app. Nothing in this plan may make the app need a server to start, open a filter, edit or compile.
- Tasks 2 to 4 change **no behaviour and no database schema** of the media player. Its existing tests pass with only namespace and registration changes, and `dotnet ef migrations has-pending-model-changes` reports none. A test that needs any other change is a finding.
- The shared library never references the media player or the item filter.
- Never commit. End each task with `git add` of the files it touched, by name. The working tree holds unrelated uncommitted work: leave it alone.
- Pre-production: no backfill or compatibility code for old server data.
- Switches list every case. No logic in Razor markup.
- EF migrations: name them for what they add. Do not touch the item filter's game-data context.
- Integration tests live in `Noxy.NET.Test/Noxy.NET.Test.IntegrationTest`; follow the media player's setup.

## Review Focus

- The media player behaves exactly as before the move: sign-up gate, banned accounts, refresh reuse, rate limits, rights. (Tasks 2 to 4)
- A push with a stale revision is rejected, and nothing of it is written. (Task 5)
- One user can never read or write another's items. (Task 6)
- A fresh item filter server is closed to strangers. (Task 7)
- Logging in never loses local data: the first-login upload is a copy, and the local library stays until the user confirms. (Task 8)
- Going offline while logged in reads the cache and queues nothing yet: saving says clearly that it did not reach the server. (Task 8)

---

### Task 1: Read the media player's server, decide what is shared

- [x] Done. See "What Task 1 found" at the end.

---

### Task 2: Shared.Server, accounts and tokens (domain and application)

**Files:**
- Create: `Shared/Noxy.NET.Shared.Server/` (net11, in `Noxy.NET.sln`; references `Noxy.NET.Shared`)
- Move from `Noxy.NET.MediaPlayer.Domain`: `EntityUser`, `EntityExternalLogin`, `EntityRefreshToken`, `EntityInvite` and their base, `InviteStatusEnum`, `RegistrationModeEnum`, `UserStateEnum`, `ExternalLoginProviderEnum`, the authentication and invite exceptions, `ResponseAuthentication`, `ResponseRegistrationMode`
- Move from `.Application`: the four authentication commands, requests and handlers with `BaseHandlerAuthentication`; `ConfigJwt`, `ConfigGoogle`, `ConfigRegistration`; `PasswordHashService`, `TokenService`, `GoogleTokenService`, `InviteCodeService`, `RegistrationGateService` and their interfaces and models

**Interfaces:**
- Produces: `IAccountUnitOfWork : IAsyncDisposable { IAuthenticationRepository Authentication; IInviteRepository Invites; Task Commit(CancellationToken) }` and `IAccountUnitOfWorkFactory`. `IInviteRepository` is the invite part of `IAdminRepository`, which then extends it. The media player's `IUnitOfWork` extends `IAccountUnitOfWork`.
- Produces: `IRegistrationPolicy { Task<RegistrationModeEnum> GetMode(IAccountUnitOfWork, CancellationToken); Task<Guid?> GetDefaultRoleID(IAccountUnitOfWork, CancellationToken) }`, implemented by the host. The media player reads its `ServerSetting` and roles; the item filter returns no role.
- Stays in the media player: roles, rights, user removal, the admin handlers, `CleanupService` except the refresh-token step, which becomes a shared method it calls.

- [ ] **Step 1:** Run both test projects and write the counts in the ledger as the baseline.
- [ ] **Step 2:** Create the project and move the files; `git mv` keeps history. Add `IRegistrationPolicy` with a test for the media player's implementation: saved mode, and a default role that was deleted gives none.
- [ ] **Step 3:** Confirm the Mediator source generator finds the handlers in the referenced assembly (the media player's host has `ValidateOnBuild`; an end-to-end sign-up test proves it).
- [ ] **Step 4:** Build, run both test projects against the baseline. `git add`.

---

### Task 3: Shared.Server, persistence

**Files:**
- Move: `TableUser`, `TableExternalLogin`, `TableRefreshToken`, `TableInvite`, their mappers and type configurations, `AuthenticationRepository`, the invite methods of `AdminRepository`

**Interfaces:**
- Produces: `modelBuilder.ApplyAccountConfigurations()`; repositories that take any `DbContext` and use `Set<T>()`.
- `TableUser` keeps `RoleID` but loses the `Role` navigation; the media player configures that foreign key (`Restrict`) in its own context.

- [ ] **Step 1:** Move; keep table, column, index and delete-behaviour names.
- [ ] **Step 2:** `dotnet ef migrations has-pending-model-changes` on the media player: none. If the snapshot names the moved types, update the snapshot and designer files only, with no new operations.
- [ ] **Step 3:** Run both test projects against the baseline. `git add`.

---

### Task 4: Shared.Server, the HTTP part

**Files:**
- Move from `.API`: `AuthController`, the JWT bearer setup, the auth rate limit and forwarded headers, the authentication entries of `ApiExceptionHandler`, `UserControllerBase`

**Interfaces:**
- Produces: `services.AddAccountApi()`, and `IAccountStatus { Task<bool> IsActive(Guid userID, CancellationToken) }` that the bearer validation calls. Server status (`/Auth/Status`) answers with a name the host sets.
- The right policies and `RightAuthorizationHandler` stay in the media player.

- [ ] **Step 1:** Move. The routes stay `/Auth/...`; a route test lists them before and after.
- [ ] **Step 2:** Run both test projects against the baseline. `git add`.

---

### Task 5: Server projects and the item store

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.API/`, `Noxy.NET.PoE2ItemFilter.ServerPersistence/` (separate from the game-data context)
- Test: `Noxy.NET.Test.UnitTest/PoE2ItemFilter/ServerItemStoreTest.cs`

**Interfaces:**
- Produces: table `LibraryItem { UserID, Kind, ItemID, Json, Revision, IsDeleted, UpdatedAt }` (one row per item; `Kind` is color, block, group or filter) and `LibraryRevision { UserID, Revision }`, bumped on every accepted push. The account tables of Task 3, and a `ServerSetting` row holding the registration mode. `IServerLibraryStore { Task<LibrarySnapshot> Read(userID); Task<PushResult> Push(userID, baseRevision, IReadOnlyList<ItemChange>) }`.

- [ ] **Step 1: Write the tests**

```csharp
[Fact] public async Task Push_BumpsTheRevision_AndStoresTheItems()
[Fact] public async Task Push_StaleBaseRevision_IsRejected_AndWritesNothing()
[Fact] public async Task Push_Delete_KeepsTheRowAsDeleted()      // the trash and later sync need it
[Fact] public async Task Read_ReturnsOnlyThatUsersItems()
[Fact] public async Task TwoUsers_SameItemID_AreSeparate()
```

- [ ] **Step 2: Implement** with a transaction around revision check and write. A push is all or nothing.
- [ ] **Step 3:** Run. `git add`.

---

### Task 6: Endpoints

**Files:**
- Create: `API/Controllers/LibraryController.cs`, request and response models in `API/Models`

**Interfaces:**
- Produces: `GET /library` (snapshot and revision), `GET /library/changes?since=<revision>`, `PUT /library` (base revision and changes; `409` with the current revision when stale).

- [ ] **Step 1: Integration tests:** unauthenticated is `401`; a push then a read round-trips; stale is `409` and writes nothing; user B cannot see user A's items by any route.
- [ ] **Step 2: Implement.** The user ID comes from the token's `sub`, never from a request field. Limit the size of one push, and reject an item whose JSON is not a valid item of its kind (the same models and `FilterStore` converters the client uses).
- [ ] **Step 3:** Run both test projects. `git add`.

---

### Task 7: Accounts and invites on the item filter server

**Files:**
- Modify: the item filter `API/Program.cs` and `appsettings.json`
- Create: `API/Controllers/InviteController.cs`

**Interfaces:**
- Consumes: `AddAccountApi`, `IRegistrationPolicy`, `IAccountStatus`, `IInviteRepository`.
- Produces: `GET/POST/DELETE /invites` and `PUT /registration-mode`, for administrators (emails in config) only. No roles and no user removal in the first version.

- [ ] **Step 1:** Integration tests: a stranger cannot register on a fresh server; the owner registers with the setup key; an invite works once; a signed-in non-owner cannot make invites.
- [ ] **Step 2:** Implement and wire sign-up, sign-in and refresh.
- [ ] **Step 3:** Run both test projects. `git add`.

---

### Task 8: The client switch

**Files:**
- Create: `Application/Interfaces/ILibraryRemote.cs`, `Storage/RemoteLibraryStore.cs`, `Storage/LibraryStoreSwitch.cs`, `Presentation/Features/Account/{AccountState,AccountActions,AccountReducers,AccountEffects}.cs`, `WindowsApp/Components/Settings/AccountSection.razor`
- Modify: the registration of `ILibraryStore`, `Pages/Settings.razor`

**Interfaces:**
- Consumes: `ILibraryStore` (library plan, Task 5), `/Auth/...`, `/library`.
- Produces: `AccountState { Server address, signed-in user, status }`; `LibraryStoreSwitch : ILibraryStore`.
- The media player's client session code (`SessionService`, `AuthApiClient`, `SecureSessionStorage`) is not part of Tasks 2 to 4. Read it first; rule here whether to share or copy it, and ask the user if sharing means moving files.

- [ ] **Step 1: Write the tests** with a fake remote: signed out never calls the remote; signed in reads the server snapshot and writes the cache; a failed remote write leaves the cache written, reports the failure and does not claim success; sign-out keeps the local copy.
- [ ] **Step 2:** `AccountSection`: server address (a text input; see `docs/temp/plans/2026-12-05-server-dialog.md` and `2026-12-14-phone-server-address.md`), sign in, sign out, with an invite code field when signing up. Invites for the owner are a list in the same section.
- [ ] **Step 3: First login.** If the server library is empty and the local one is not, offer "Upload my library" (a copy). If both have items, show both counts and ask: keep the server's, upload mine into it (merge by ID, skipping those that exist), or cancel.
- [ ] **Step 4:** The library effects write through the switch; the debounce stays.
- [ ] **Step 5:** Build, run both test projects, and check in the app against a local server: sign up with the setup key, upload, edit, sign out, sign in on a fresh app-data folder and see the library arrive. `git add`.

---

## What Task 1 found

| Piece | Today | Goes to |
|---|---|---|
| Sign-up, sign-in, Google, refresh; password, token and Google services | media player Application | Shared.Server |
| Invite codes and the registration gate | Application; the gate reads `ServerSetting` and roles | Shared.Server, with `IRegistrationPolicy` for those two reads |
| Account tables and repository | Persistence; `User` has a foreign key to `Role` | Shared.Server; the foreign key stays configured by the media player |
| Invite repository methods | part of `IAdminRepository` | split into `IInviteRepository` |
| Roles, rights, user removal, admin endpoints and panel | media player | stays |
| JWT setup, auth rate limit, forwarded headers, auth exceptions | media player API | Shared.Server |
| Rights check on each request | `IRightsService.IsActive` in bearer validation | `IAccountStatus` |
| CQRS | Mediator source generator | same, both hosts |
| Database | SQLite | same, a separate file for the item filter |
| Hosting | `Noxy.NET.MediaPlayer/deploy/deploy.ps1` | a deploy script for the filter server is not in this plan |
