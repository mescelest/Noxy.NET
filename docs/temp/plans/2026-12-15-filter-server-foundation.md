# Item filter server: foundation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A server that stores a logged-in user's library, with revisions, and a client that switches from the local library to the server one on login. This is build step 3 of the spec. It has no publishing, search, offline queue or invites: those are in the outline plan (`2026-12-15-filter-server-publish-sync-outline.md`).

**Architecture:** A new ASP.NET API project and persistence project for the item filter, following the media player's layering (API, Application, Domain, Persistence) and its authentication and invite-only registration. The client keeps its `ILibraryStore`; a `RemoteLibraryStore` implements the same interface over HTTP, and a `LibraryStoreSwitch` picks local or remote by login state. Items are stored as rows (kind, ID, JSON, revision), not as one blob, so a later merge works on items.

**Tech Stack:** .NET 11, ASP.NET Core, EF Core with the media player's database provider, JWT as the media player does, Fluxor, xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-15-library-and-server-design.md`
**Depends on:** `docs/temp/plans/2026-12-15-filter-local-library.md` (all tasks done).

## Global Constraints

- Not logged in is the full app. Nothing in this plan may make the app need a server to start, open a filter, edit or compile.
- Reuse the media player's pattern for accounts, roles and invites before writing anything. Task 1 is reading, and its output is a short list of what is reused as it is, what is copied, and what is shared. If something reusable lives inside the media player projects, move it to `Noxy.NET.Shared` in its own task rather than referencing the media player from the item filter.
- Never commit. End each task with `git add` of the files it touched, by name. The working tree holds unrelated uncommitted work: leave it alone.
- Pre-production: no backfill or compatibility code for old server data (there is none).
- Switches list every case. No logic in Razor markup.
- EF migrations: name them for what they add. Check how `Noxy.NET.PoE2ItemFilter.Persistence` names and runs them (it has a game-data context with migrations already), and do not touch that context.
- Unit tests as in the library plan; integration tests live in `Noxy.NET.Test/Noxy.NET.Test.IntegrationTest`: check how the media player's are set up and follow that.

## Review Focus

- A push with a stale revision is rejected, and nothing of it is written. (Task 3)
- Logging in never loses local data: the first-login upload is a copy, and the local library stays until the user confirms. (Task 5)
- One user can never read or write another's items. (Task 3)
- Going offline while logged in reads the cache and queues nothing yet (queueing is the sync plan): saving says clearly that it did not reach the server. (Task 5)

---

### Task 1: Read the media player's server, decide what is shared

No code. Output: a section at the end of this plan, "What Task 1 found", with the list below filled in, committed with the plan.

- [ ] Read `docs/specs/mediaplayer/2026-11-15-authentication-design.md`, `2026-12-04-invite-only-registration-design.md`, `2026-12-04-invites-page-design.md` and `2026-11-15-backend-cqrs-design.md`, and `Noxy.NET.MediaPlayer.API/Program.cs`, `ServiceCollectionExtensions.cs`, `Authorization`, `Controllers`.
- [ ] List: auth (sign-up, sign-in, refresh, Google), roles and invites, rate limiting, exception handling, CQRS, the database provider, and how the API is hosted and configured. For each: shared already, movable to `Noxy.NET.Shared`, or copy.
- [ ] Decide, and write down, whether the item filter server is its own host or an extra set of endpoints in the media player's API. Recommendation to check against what is found: its own host, with the same user accounts only if they can share a user database without sharing the media player's data; otherwise separate accounts.

---

### Task 2: Server projects and the item store

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.API/`, `.Persistence` additions in a new `Server` namespace or a new `Noxy.NET.PoE2ItemFilter.ServerPersistence` project (Task 1 decides: do not mix with the game-data context)
- Test: `Noxy.NET.Test.UnitTest/PoE2ItemFilter/ServerItemStoreTest.cs`

**Interfaces:**
- Produces: table `LibraryItem { UserID, Kind, ItemID, Json, Revision, IsDeleted, UpdatedAt }` (one row per item; `Kind` is color, block, group or filter) and `LibraryRevision { UserID, Revision }` (the user's current library revision, bumped on every accepted push). `IServerLibraryStore { Task<LibrarySnapshot> Read(userID); Task<PushResult> Push(userID, baseRevision, IReadOnlyList<ItemChange>) }`.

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

### Task 3: Endpoints

**Files:**
- Create: `API/Controllers/LibraryController.cs`, request and response models in `API/Models`

**Interfaces:**
- Produces: `GET /library` (snapshot and revision), `GET /library/changes?since=<revision>` (items changed after it), `PUT /library` (base revision and changes; `409` with the current revision when stale).

- [ ] **Step 1: Integration tests** (follow the media player's setup): unauthenticated is `401`; a push then a read round-trips; stale is `409` and writes nothing; user B cannot see user A's items by any route.
- [ ] **Step 2: Implement.** The user ID comes from the token's `sub`, never from a request field. Limit the size of one push, and reject an item whose JSON is not a valid item of its kind (use the same models and `FilterStore` converters the client uses, so a bad item is rejected on the server and not just on the client).
- [ ] **Step 3:** Run both test projects. `git add`.

---

### Task 4: Accounts and invites

**Files:** per Task 1's findings.

- [ ] **Step 1:** Wire in sign-up, sign-in and refresh as Task 1 decided, with the invite-only registration mode and the owner configured in server settings. A fresh server is never open by accident, as the media player's spec requires.
- [ ] **Step 2:** Integration tests for the same cases the media player tests for invite-only (a stranger cannot register; an invite works once; the owner is by config).
- [ ] **Step 3:** `git add`.

---

### Task 5: The client switch

**Files:**
- Create: `Application/Interfaces/ILibraryRemote.cs`, `Storage/RemoteLibraryStore.cs`, `Storage/LibraryStoreSwitch.cs`, `Presentation/Features/Account/{AccountState,AccountActions,AccountReducers,AccountEffects}.cs`, `WindowsApp/Components/Settings/AccountSection.razor`
- Modify: the registration of `ILibraryStore`, `Pages/Settings.razor`

**Interfaces:**
- Consumes: `ILibraryStore` (library plan, Task 5).
- Produces: `AccountState { Server address, signed-in user, status }`; `LibraryStoreSwitch : ILibraryStore` that reads and writes the local store when signed out, and the remote store (with the local one as a cache) when signed in.

- [ ] **Step 1: Write the tests** with a fake remote: signed out never calls the remote; signed in reads the server snapshot and writes the cache; a failed remote write leaves the local cache written, reports the failure, and does not claim success; sign-out keeps the local copy.
- [ ] **Step 2:** `AccountSection` in the settings: server address (a text input; see `docs/temp/plans/2026-12-05-server-dialog.md` and `2026-12-14-phone-server-address.md` for how the media player asks for it), sign in, sign out, with an invite code field when signing up.
- [ ] **Step 3: First login.** If the server library is empty and the local one is not, offer "Upload my library" (a copy, the local library stays). If both have items, show both counts and ask: keep the server's, upload mine into it (merge by ID, skipping those that exist), or cancel. Never overwrite either side without this question.
- [ ] **Step 4:** The library effects from the library plan write through the switch; the debounce stays.
- [ ] **Step 5:** Build, run both test projects, and check in the app against a local server: sign up with an invite, upload, edit, sign out, sign in on a fresh app-data folder and see the library arrive. `git add`.

---

## What Task 1 found

(Filled in by Task 1.)
