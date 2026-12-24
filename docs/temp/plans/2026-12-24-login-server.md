# Login Server (Noxy Accounts) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A new server that owns accounts, per-app roles, invites, access requests, bans and mail, and tells a service whether a token is good.

**Architecture:** `Noxy.NET.Accounts.API` (controllers and services) over `Noxy.NET.Accounts.ServerPersistence` (EF Core SQLite). Every account route is under `/apps/{app}/`, so the existing client can later point at it with that as its base address. It reuses the shared password, invite code, Google and mail services; it does **not** use the shared account handlers, tables or Mediator. The three existing servers are not touched.

**Tech Stack:** .NET 11, ASP.NET Core, EF Core SQLite, JWT bearer, xunit v3.

**Spec:** `docs/specs/shared/2026-12-24-login-server-design.md` (this is plan 1 of 3; plan 2 is Noxy Admin and the deploy tool entry, plan 3 moves the services over)

## Global Constraints

- Sign-up modes: `Closed` (until set), `InviteOnly`, `Open`, per app.
- Every app has built-in roles **User** (no rights; cannot be deleted, renamed or given rights) and **Administrator** (all rights). The default role is User until changed, is never empty, never Administrator, and cannot be deleted.
- Rights: `Invite = 1`, `ManageUsers = 2`, `ManageRoles = 4`. They count only within their app.
- The owner (`Registration:AdministratorEmailList`, email verified) is Administrator in every app and cannot be changed or banned. Only the owner gives or takes Administrator, bans, unbans and deletes accounts.
- Nothing is deleted without a request to delete it. No timer removes accounts or data.
- A sign-in is for one app; its token is refused everywhere else.
- App key `accounts` is built in (the login server itself; only the owner has access there).
- Never commit; `git add` new files only. One class per file. No Async suffix without a sync twin. Named `Program` class, not top-level statements.
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.IntegrationTest [-- -class "*Name"]` (and `UnitTest`); `dotnet test` is refused. Give test commands `< /dev/null`.
- Migrations are made with `dotnet ef migrations add`.

## Review Focus

- A token from one app used on another app's routes or token check: refused (Tasks 2, 3).
- A role taken away in an `Open` app, then signing in again: no access, not a new default role (Task 5).
- A manager acting on themselves, the owner, or someone with rights the manager lacks: refused (Tasks 5, 6).
- A service that cannot be reached while its data is deleted: the request fails and nothing is marked deleted (Tasks 5, 7).
- A banned person still holding a valid access token: the check says invalid (Task 7).

---

### Task 1: The server starts

**Files:**
- Create: `Noxy.NET.Accounts/Noxy.NET.Accounts.API/` (`.csproj`, `Program.cs`, `ApiExceptionHandler.cs`, `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json` port 5194, `Configurations/ConfigApp.cs`, `ConfigApps.cs`, `Controllers/AuthController.cs` with `Status` only)
- Create: `Noxy.NET.Accounts/Noxy.NET.Accounts.ServerPersistence/` (`.csproj`, `AccountsContext.cs`, `Tables/*.cs`, `ServerPersistenceServiceCollectionExtensions.cs`, `Migrations/`)
- Modify: `Noxy.NET.sln`; `Noxy.NET.Test.IntegrationTest.csproj` (reference the API; link `FakeMailSender.cs`)
- Test: `Noxy.NET.Test.IntegrationTest/Accounts/AccountsApiFactory.cs`, `StartTest.cs`

**Interfaces — Produces:**
- Tables: `TableUser(Email unique, IsEmailVerified, PasswordHash?, IsBanned)`, `TableExternalLogin(UserID, Provider, ProviderKey)`, `TableRefreshToken(UserID, AppKey, TokenHash, TimeExpires, TimeRevoked?)`, `TableApp(Key PK, RegistrationMode, DefaultRoleID)`, `TableRole(AppKey, Name, Rights, Kind: Custom|User|Administrator)`, `TableMembership(UserID+AppKey unique, RoleID?, IsDataDeleted)`, `TableRequest(UserID+AppKey unique)`, `TableInvite(AppKey, EmailBound, CodeHash, CreatedByUserID, TimeExpires, TimeRevoked?, UsedByUserID?)`. All but `TableApp` derive from `BaseTable`; users cascade to their rows.
- A membership row means the person has been in the app; `RoleID == null` means their role was taken away.
- `ConfigApp { string Key, Name, Secret, Address }`, `ConfigApps { List<ConfigApp> List }`, bound from the `Apps` array.
- `AccountsApiFactory(Dictionary<string,string?>? overrides = null)` configured with apps `mediaplayer` and `idlegame` (with `Address`), owner `server-owner@example.com`, `SetupKey`, `FakeMailSender Mail`, `FakeAppServer Apps` (an `HttpMessageHandler` behind the named client `AppData`, recording requests, `HttpStatusCode Answer`).

`Program` registers `ConfigApps`, `ConfigJwt`, `ConfigRegistration`, `ConfigMail`, `ConfigGoogle` (validated on start), `IPasswordHashService`, `IInviteCodeService`, `IGoogleTokenService`, `IMailSender`; forwarded headers and the auth rate limit as the other servers. Do **not** call `AddAccounts`. Because it references `Shared.Server.Api`, remove that assembly's application part, or its `AuthController` comes along. At start the database is migrated and each configured app, plus `accounts`, gets its `TableApp` row and two built-in roles.

- [ ] **Step 1: Write the failing tests** (`StartTest`)
- `Status_NamesTheLoginServer`: `GET /apps/mediaplayer/Auth/Status` → `Noxy.NET.Accounts`.
- `UnknownApp_IsNotFound`: `/apps/nothing/Auth/Status` → 404.
- `SharedAuthRoutes_AreNotThere`: `GET /Auth/Status` → 404.
- `EachApp_HasItsBuiltInRolesAndIsClosed`: from the context, `mediaplayer`, `idlegame`, `accounts` each have roles `User` (rights 0) and `Administrator` (rights 7), mode `Closed`, default `User`. Starting a second factory on the same database adds nothing.
- `Start_WithABadApp_Fails` (theory): key `accounts`; a repeated key; key `Bad Key`; secret under 32 characters; address `not-a-url` → `OptionsValidationException` naming `Apps`.
- [ ] **Step 2: Run, expect build errors.**
- [ ] **Step 3: Implement**, then `dotnet ef migrations add AccountsInitial`.
- [ ] **Step 4: Run `-class "*StartTest"`.** Expected: PASS.
- [ ] **Step 5:** `git add` the new folders and files.

---

### Task 2: Signing up and in

**Files:**
- Create: `API/Services/TokenIssuer.cs`, `SignUpService.cs`, `SignInService.cs`, `AccessService.cs`, `AppTokenRequirement.cs` (+ handler), `Controllers/AccessController.cs`; `Shared/Noxy.NET.Shared/Accounts/ResponseAccess.cs`
- Modify: `API/Controllers/AuthController.cs`
- Test: `IntegrationTest/Accounts/SignInTest.cs`

**Interfaces — Produces:**
- Routes: `POST apps/{app}/Auth/SignUp|SignIn|Google|Refresh`, `GET apps/{app}/Auth/RegistrationMode`, with the shared request and response types; `GET apps/{app}/Access` → `ResponseAccess { string Email; string? RoleName; int Rights; bool HasAccess, IsAdministrator, IsOwner, IsRequested }`.
- Access token: JWT with `sub`, `email`, `jti`, `aud` = app key, signed with `Authentication:Secret`. Refresh tokens are stored with their app and rotate.
- `AccessService.Resolve(Guid userID, string appKey)` → `ResponseAccess`; the one place rights are worked out. Every later task asks it.
- Signed-in routes require `aud` == `{app}` and an account that is not banned.

Rules: sign-up of a new account follows the app's mode (`Closed` refused; `InviteOnly` needs a waiting invite for this app and email; `Open` free) and gives the default role. The owner address needs the setup key with a password, nothing with Google. An existing email on sign-up → 409. Google sign-in of an unknown account follows the sign-up rules; on `accounts` only the owner. Sign-in without a membership in an `Open` app adds the default role; in any other case it succeeds with no access. Banned → the same answer as a wrong password. Errors map through `AccountProblems`.

- [ ] **Step 1: Write the failing tests** (`SignInTest`)
- `Owner_NeedsTheSetupKey_AndIsAdministratorEverywhere`: without key 403; with it, `Access` on `mediaplayer`, then signing in to `idlegame` and `accounts`, says `IsOwner`, `IsAdministrator`, rights 7.
- `ClosedApp_RefusesANewAccount`: 403 with `ErrorCodeRegistrationClosed`.
- `OpenApp_GivesTheDefaultRole`: `RoleName == "User"`, `HasAccess`.
- `AccountFromAnotherApp_SignsInToAnOpenApp_AndGetsTheRole`; `…ToAClosedApp_HasNoAccess` (200 sign-in, `HasAccess` false).
- `SignUp_WithAnEmailThatHasAnAccount_IsAConflict`.
- `Token_OfOneApp_IsRefusedByAnother`: a `mediaplayer` token on `GET apps/idlegame/Access` → 401/403; same for its refresh token on `apps/idlegame/Auth/Refresh`.
- `Refresh_Rotates`: the old refresh token is refused the second time.
- [ ] **Step 2: Run, expect failures.** **Step 3: Implement.** **Step 4: Run, expect PASS.** **Step 5:** `git add`.

---

### Task 3: A service asks about a token

**Files:**
- Create: `API/Controllers/TokenController.cs`; `Shared/Noxy.NET.Shared/Accounts/ResponseTokenCheck.cs`
- Test: `IntegrationTest/Accounts/TokenCheckTest.cs`

**Interfaces — Produces:** `GET apps/{app}/Token`, headers `X-App-Secret` (the app's) and `Authorization: Bearer <the user's token>` → `ResponseTokenCheck { bool IsValid; Guid UserID; string Email; bool HasAccess; int Rights; bool IsAdministrator }`. Wrong or missing secret → 401. A bad, expired, other-app or banned user's token → 200 with `IsValid` false and nothing else filled. Not rate limited. Secrets compared in fixed time.

- [ ] **Step 1: Failing tests:** `GoodToken_SaysWhoAndWhatTheyMayDo`; `NoRole_IsValidWithoutAccess`; `OtherAppsToken_IsInvalid`; `OtherAppsSecret_IsRefused`; `Rubbish_IsInvalid`.
- [ ] **Steps 2–5:** run (fail), implement, run (PASS), `git add`.

---

### Task 4: Invites, requests and mail

**Files:**
- Create: `API/Controllers/InviteController.cs`, `Services/InviteService.cs`, `RequestService.cs`, `AccessMail.cs`; `Shared/.../Accounts/RequestRedeemCode.cs`
- Modify: `Shared/.../Accounts/ResponseInviteCreated.cs` (add `bool IsGranted`), `AccessController.cs`
- Test: `IntegrationTest/Accounts/InviteTest.cs`, `RequestTest.cs`

**Interfaces — Produces:** `apps/{app}/Invites` (GET the caller's own, POST `RequestInviteCreate`), `GET Invites/Options`, `DELETE Invites/{id}`; `POST apps/{app}/Access/Request`; `POST apps/{app}/Access/Redeem`. `AccessMail.Compose(string appName, string serverAddress)` → subject `You now have access to {appName}`.

Rules: inviting needs `Invite`; revoking another's invite needs `ManageUsers`. A new address gets a code, mailed with `InviteMail.Compose(app.Name, code, minutes, app.Address)`. An address that has an account gets the default role at once (`IsGranted`, empty `Code`, access mail); if that person's role had been taken away, the inviter needs `ManageUsers` (else 403). The address is reduced to the bare address as `HandlerInviteCreate` does. `Redeem` gives the default role for a waiting invite of this app and the caller's email. A request needs a signed-in account without access; a second one while waiting changes nothing; it works in any mode.

- [ ] **Step 1: Failing tests:** `Invite_MailsTheCode_AndItLetsTheAddressSignUp`; `Invite_ForOneApp_DoesNotOpenAnother`; `Invite_OfAnExistingAccount_GivesTheRole_AndMailsSo`; `Invite_WithoutTheRight_IsForbidden`; `Invite_OfSomeoneRemoved_NeedsManageUsers`; `Redeem_GivesTheRole_OnlyForTheCallersEmail`; `Request_IsKeptOnce_AndShowsInAccess` (`IsRequested`).
- [ ] **Steps 2–5:** run (fail), implement, run (PASS), `git add`.

---

### Task 5: Managing an app's users

**Files:**
- Create: `API/Controllers/UserController.cs`, `Services/MembershipService.cs`, `AppDataService.cs`; `Shared/.../Accounts/ResponseAppUser.cs`, `ResponseAccessRequest.cs`, `RequestRoleAssign.cs`, `RequestUserAdd.cs`
- Test: `IntegrationTest/Accounts/UserManagementTest.cs`

**Interfaces — Produces:**
- `GET apps/{app}/Users` → `List<ResponseAppUser { Guid ID; string Email; Guid? RoleID; string? RoleName; bool IsOwner, IsBanned }>`: those with a role, or a membership whose data is not deleted.
- `POST apps/{app}/Users` `RequestUserAdd { string Email; Guid RoleID }`; `PUT Users/{id}/Role` `RequestRoleAssign { Guid? RoleID }` (null takes it away); `DELETE Users/{id}/Data`.
- `GET apps/{app}/Requests`; `POST Requests/{userID}/Approve` (`RequestRoleAssign`); `DELETE Requests/{userID}`.
- `AppDataService.Delete(string appKey, Guid userID)` → bool: `DELETE {app.Address}/AccountData/{userID}` with `X-App-Secret`, client `AppData`, 30 s timeout; false on no address, no connection or a non-success answer. (The services answer it in plan 3.)

Rules: all need `ManageUsers`. Nobody changes themselves or the owner. The caller must hold every right of the target's current role and of the new one; only the owner gives or takes Administrator. Deleting data needs the role taken away first (409), then on success sets `IsDataDeleted`; on failure 502 and nothing changes. Giving a role clears `IsDataDeleted`, removes the waiting request and, on approve or add, mails access.

- [ ] **Step 1: Failing tests:** `Users_ListsOnlyThisAppsPeople`; `TakingTheRole_ShutsThemOut_EvenInAnOpenApp` (sign in again → `HasAccess` false); `Manager_CannotTouchThemselves_TheOwner_OrSomeoneStronger` (theory); `OnlyTheOwner_GivesAdministrator`; `AddByEmail_GivesAnExistingAccountTheRole` (unknown email 404); `Approve_GivesTheRole_AndMails`; `Dismiss_LetsThemAskAgain`; `DeleteData_CallsTheService_AndLeavesTheList`; `DeleteData_WhenTheServiceFails_IsNotReportedDone` (`Apps.Answer = 500` → 502, still listed); `DeleteData_WhileTheyHaveARole_IsRefused`.
- [ ] **Steps 2–5:** run (fail), implement, run (PASS), `git add`.

---

### Task 6: Roles and settings

**Files:**
- Create: `API/Controllers/RoleController.cs`, `SettingsController.cs`, `Services/RoleService.cs`; `Shared/.../Accounts/ResponseAppRole.cs`, `RequestAppRoleSave.cs`, `ResponseAppSettings.cs`, `RequestAppSettings.cs`
- Test: `IntegrationTest/Accounts/RoleTest.cs`

**Interfaces — Produces:** `apps/{app}/Roles` (GET, POST), `Roles/{id}` (PUT, DELETE), `ResponseAppRole { Guid ID; string Name; int Rights; bool IsBuiltIn }`; `apps/{app}/Settings` (GET, PUT) with `{ RegistrationModeEnum Mode; Guid DefaultRoleID }`.

Rules: listing roles needs `ManageUsers` or `ManageRoles`; changing them `ManageRoles`; settings need Administrator. Names 1–50 characters, unique in the app. A role holds only rights its editor holds. Built-in roles cannot be changed or deleted. A role someone holds, or the default, cannot be deleted (409). The default cannot be Administrator or another app's role. An unknown mode is 400. `accounts` has no settable settings or roles (403).

- [ ] **Step 1: Failing tests:** `BuiltInRoles_CannotBeChangedOrDeleted`; `Role_CannotHoldMoreThanItsEditor`; `UsedOrDefaultRole_CannotBeDeleted`; `ANewSignUp_GetsTheChosenDefault`; `Default_CannotBeAdministrator_OrAnotherAppsRole`; `Settings_NeedAnAdministratorOfThatApp` (the `idlegame` Administrator is refused on `mediaplayer`).
- [ ] **Steps 2–5:** run (fail), implement, run (PASS), `git add`.

---

### Task 7: The owner's accounts

**Files:**
- Create: `API/Controllers/AccountController.cs`, `Services/AccountService.cs`; `Shared/.../Accounts/ResponseAccount.cs`, `ResponseAccountApp.cs`
- Test: `IntegrationTest/Accounts/AccountTest.cs`

**Interfaces — Produces:** under `apps/accounts/`: `GET Accounts` → `List<ResponseAccount { Guid ID; string Email; bool IsBanned, IsOwner; List<ResponseAccountApp { string AppKey; string? RoleName }> AppList }>`; `POST Accounts/{id}/Ban`, `POST Accounts/{id}/Unban`, `DELETE Accounts/{id}`. Owner only.

Rules: a ban revokes refresh tokens and unused invites they made. The owner cannot be banned or deleted. Delete calls `AppDataService` for every app where they have data; if all succeed the account and its rows go; if one fails it is 502 naming the app, the account stays banned, and the apps already done are marked so a repeat finishes the job.

- [ ] **Step 1: Failing tests:** `Ban_ShutsEveryApp_AtOnce` (sign-in refused, refresh refused, token check `IsValid` false with the old token, on both apps); `Unban_LetsThemBackWithTheirRoles`; `Delete_RemovesTheirDataInEveryApp_ThenTheAccount`; `Delete_WhenOneServiceFails_KeepsTheAccountBanned_AndARepeatFinishes`; `OnlyTheOwner` (an app Administrator → 403); `TheOwner_CannotBeBanned`.
- [ ] **Steps 2–5:** run (fail), implement, run (PASS), `git add`.

---

### Task 8: How to run it

**Files:** Create `Noxy.NET.Accounts/README.md`

- [ ] **Step 1: Write it:** what it is; every setting (`Apps__0__Key|Name|Secret|Address`, `Authentication__Secret`, `Registration__AdministratorEmailList__0`, `Registration__SetupKey`, `Mail__*` with single quotes around a password, `Google__ClientIdList__0`, `ConnectionStrings__Database`); running it from the IDE in Development; that nothing uses it yet.
- [ ] **Step 2: Run both whole test projects.** Expected: all pass.
- [ ] **Step 3:** `git add`.

---

After the last task: add a "Built (plan 1)" section to the spec.
