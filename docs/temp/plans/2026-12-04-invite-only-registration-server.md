# Invite-only registration: server Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The server decides who may create an account (Open, Invite only, Closed), has rights through roles, email-bound invites, user removal (soft and hard), and the admin endpoints for all of it. The app part is a separate plan (`2026-12-04-invite-only-registration-app.md`), except the one change that cannot wait: sign-up must still work in the app (Task 9).

**Architecture:** A shared gate service (`IRegistrationGateService`) is called by both sign-up handlers. Rights are a `[Flags]` enum held by roles; `IRightsService` computes a user's rights from the database on each check (super admin derived from config). One authorization requirement per right, plus one for super admin. A user's state (active, soft removed, hard removed) is checked when the bearer token is validated, so a removal works at once. Server-wide settings (registration mode, default role) live in a single-row table. A background service hard removes soft removed accounts after the grace period.

**Tech Stack:** .NET 10, ASP.NET Core, EF Core (SQLite), Mediator (CQRS), xUnit v3 (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*SomeTest"`; `dotnet test` is refused).

**Spec:** `docs/specs/mediaplayer/2026-12-04-invite-only-registration-design.md`

## Global Constraints

- Never commit (project memory): `git add` new files instead.
- One class per file, no magic strings, follow the layout of the existing auth code (`Commands/`, `Queries/`, `Requests/`, `Handlers/<Area>/`, `Domain/Entities`, `Persistence/Tables`, `TypeConfigurations`, both mappers, a `Fake*` per interface in the unit test project).
- Pre-production: no backfill or fallbacks for old data. Add one new migration for all schema changes of this plan (`InviteOnlyRegistration`).
- New config classes follow `ConfigCleanup` (`SectionName`, data-annotation ranges, `ValidateOnStart`), and appear in `appsettings.json`.
- Existing rate limiting (`ApiConstants.RateLimitPolicyAuth`) stays on the auth endpoints; the new anonymous mode endpoint gets the same policy.
- The registration mode is Closed until saved; a server with no `SuperAdminEmails` is Closed whatever is saved.
- Failures at sign-up must not reveal whether an email is a super-admin address, or whether a code was wrong, expired, revoked or for another email. One exception type for all of those, one message.
- Run the whole unit test suite at the end of each task (a few seconds). Integration tests (`Noxy.NET.Test.IntegrationTest`) for the auth handlers are updated in the same task as the handler.

## Review Focus

- Both sign-up doors go through the same gate; Google sign-in of an existing account is never gated (Task 4).
- Registering a super-admin email by password without the setup key fails and leaves no account; with the key the email is verified (Task 4).
- A user whose email is removed from `SuperAdminEmails` loses every right on the next request (Task 3).
- A soft removed or hard removed user cannot sign in, refresh, or use a still valid access token; nobody can sign up with a banned email or Google login (Tasks 4, 7).
- Invite consumption is atomic: the same code used twice at once creates one account (Task 5).
- The role rules: nobody edits or assigns the role they hold, a role contains only the editor's own rights, a role in use or the default role cannot be deleted (Task 6).

---

### Task 1: Domain model and configuration

**Files:**
- Create: `Domain/Enums/RegistrationModeEnum.cs` (`Closed = 0, InviteOnly = 1, Open = 2`), `Domain/Enums/UserStateEnum.cs` (`Active, SoftRemoved, HardRemoved`), `Domain/Enums/RightEnum.cs` (`[Flags]`, `None = 0, ManageInvites = 1, ManageUsers = 2, ManageRoles = 4, RemoveUsers = 8`), `Domain/Entities/EntityRole.cs` (`Name`, `RightList` as `RightEnum`), `Domain/Entities/EntityInvite.cs`, `Domain/Entities/EntityServerSetting.cs` (`RegistrationMode`, `DefaultRoleID`), `Application/Configurations/ConfigRegistration.cs`, exceptions `InviteRequiredException`, `InvalidInviteException`, `RegistrationClosedException`, `AccountBannedException`, `SetupKeyRequiredException`, `RoleNotFoundException`, `RoleInUseException`, `RoleNameInUseException`, `InvalidRoleOperationException(message)`, `UserNotFoundException`, `InviteNotFoundException`, `InvalidInviteExpiryException`, `ForbiddenException` (all in `Domain/Exceptions`, one class per file)
- Modify: `Domain/Entities/EntityUser.cs` (add `Guid? RoleID`, `UserStateEnum State`, `DateTime? TimeRemoved`, `Guid? InviteID`), `Application/Handlers/Abstractions` nothing yet, `API/appsettings.json`, `API/ApiExceptionHandler.cs` (mapping below)
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Authentication/ConfigRegistrationTest.cs`

**Interfaces:**
- Produces:
  - `ConfigRegistration` (section `Registration`): `List<string> SuperAdminEmailList` (compared normalized), `string SetupKey`, `int SoftRemoveGraceDays` (default 30, range 1-3650), `List<int> InviteExpiryMinutesList` (default 10, 60, 1440, 10080; each 1-525600), `int InviteExpiryDefaultMinutes` (default 1440, must be in the list); `bool IsSuperAdminEmail(string normalizedEmail)`.
  - `EntityInvite`: `EmailBound` (normalized), `CodeHash`, `CreatedByUserID`, `TimeExpires`, `UsedByUserID?`, `TimeRevoked?`; status is derived by the caller (`InviteStatusEnum { Waiting, Used, Expired, Revoked }` in Domain/Enums).
  - The app must tell "an invite is needed" and "the invite is wrong" from other 403s without reading titles, so `ApiError` gets an optional `Code` and `ApiExceptionHandler` writes it into the problem details as the extension `code` (like `existingID`). Codes (constants in `API/ApiConstants.cs`, no magic strings): `invite-required`, `invite-invalid`, `registration-closed`, `account-banned`, `setup-key-invalid`. Add a test beside the existing exception handler test.
  - Exception mapping in `ApiExceptionHandler`: `InviteRequiredException` 403 "An invite is needed to sign up.", `InvalidInviteException` 403 "The invite is not valid.", `RegistrationClosedException` 403 "Registration is closed.", `AccountBannedException` 403 "This account cannot be used.", `SetupKeyRequiredException` 403 "The setup key is missing or wrong.", `RoleNotFoundException`/`UserNotFoundException`/`InviteNotFoundException` 404, `RoleInUseException`/`RoleNameInUseException` 409, `InvalidRoleOperationException`/`InvalidInviteExpiryException` 400 (message), `ForbiddenException` 403.

- [ ] **Step 1: Failing tests** `ConfigRegistrationTest`: `IsSuperAdminEmail_IgnoresCaseAndSpaces`, `Validation_Fails_WhenDefaultExpiryNotInList`, `Validation_Fails_ForAnEmptyExpiryList`. (Use `Validator.TryValidateObject` or the options validation the other config tests use; look at an existing config test first.)
- [ ] **Step 2:** run `-class "*ConfigRegistrationTest"`; expect FAIL (types missing).
- [ ] **Step 3:** Add all files above. `ConfigRegistration` implements `IValidatableObject` for the list rules. Register with `AddOptions<ConfigRegistration>().BindConfiguration(...).ValidateDataAnnotations().ValidateOnStart()` where `ConfigCleanup` is registered. Add the section to `appsettings.json` with `SuperAdminEmailList: []`, an empty `SetupKey`, and the defaults. Add the exception mappings.
- [ ] **Step 4:** run the suite; expect PASS. `git add` new files.

### Task 2: Persistence

**Files:**
- Create: `Persistence/Tables/Authentication/TableRole.cs`, `TableInvite.cs`, `TableServerSetting.cs`; type configurations for each; a repository `Persistence/Repositories/AdminRepository.cs` with `Application/Interfaces/Repositories/IAdminRepository.cs`; migration `InviteOnlyRegistration` (generate with `dotnet ef migrations add InviteOnlyRegistration` in `Noxy.NET.MediaPlayer.Persistence`, startup project the API)
- Modify: `Persistence/Tables/Authentication/TableUser.cs`, `DataContext.cs`, `UserTypeConfiguration.cs`, both mappers, `IUnitOfWork`/`UnitOfWork` (add `Admin`), `AuthenticationRepository`/`IAuthenticationRepository` (below), `Noxy.NET.Test/.../Fakes/FakeStore.cs`, `FakeUnitOfWork*`, `FakeAuthenticationRepository.cs`, new `FakeAdminRepository.cs`
- Test: `Noxy.NET.Test.IntegrationTest/MediaPlayer/Admin/AdminRepositoryTest.cs` (see how the existing integration tests build a SQLite database)

**Interfaces:**
- `IAdminRepository`:
  - Settings: `Task<EntityServerSetting> GetServerSetting(ct)` (returns defaults, `Closed` and no default role, when no row exists), `Task SetRegistrationMode(RegistrationModeEnum, ct)`, `Task SetDefaultRole(Guid? roleID, ct)` (upserts the single row).
  - Roles: `Task<List<EntityRole>> GetRoleList(ct)`, `Task<EntityRole?> FindRole(Guid id, ct)`, `Task<bool> RoleNameExists(string name, Guid? exceptID, ct)`, `void AddRole(EntityRole)`, `Task<bool> TryUpdateRole(EntityRole, ct)`, `Task DeleteRole(Guid id, ct)`, `Task<int> CountUsersWithRole(Guid roleID, ct)`.
  - Users: `Task<List<EntityUser>> GetUserList(ct)` (no password hash needed by callers, but the entity is shared), `Task SetUserRole(Guid userID, Guid? roleID, ct)`, `Task SetUserState(Guid userID, UserStateEnum state, DateTime? timeRemoved, ct)`, `Task<List<Guid>> GetSoftRemovedBefore(DateTime time, ct)`, `Task<bool> BannedEmailOrLoginExists(...)` is not needed: banned users keep their row, so `EmailExists` and `FindExternalLogin` already find them and the gate checks `State`.
  - Invites: `void AddInvite(EntityInvite)`, `Task<List<EntityInvite>> GetInviteList(ct)`, `Task<EntityInvite?> FindInvite(Guid id, ct)`, `Task<EntityInvite?> FindInviteByCodeHash(string hash, ct)`, `Task<bool> TryConsumeInvite(Guid inviteID, Guid userID, DateTime now, ct)` (a single conditional `ExecuteUpdate`: `UsedByUserID == null && TimeRevoked == null && TimeExpires > now`; true when exactly one row changed), `Task<bool> TryRevokeInvite(Guid id, DateTime now, ct)` (only while waiting), `Task RevokeUnusedInvitesOf(Guid userID, DateTime now, ct)`.
- `TableUser` gains `RoleID` (nullable FK to `TableRole`, `OnDelete(Restrict)`), `State`, `TimeRemoved`, `InviteID` (nullable, no FK cascade). `TableRole.Name` unique (case-insensitive: store and compare the trimmed name with `NOCASE` collation or a normalized key, as the metadata names do). `TableInvite.CodeHash` unique index. `TableServerSetting` has a fixed `ID` so there is one row.

- [ ] **Step 1: Failing repository tests** (integration): `GetServerSetting_ReturnsClosedWithNoRole_WhenNothingSaved`, `SetRegistrationMode_ThenGet_ReturnsIt`, `Role_AddFindUpdateDelete`, `RoleNameExists_IgnoresCase_AndExcludesItself`, `DeleteRole_Refused_WhileAUserHasIt` (FK restrict), `TryConsumeInvite_WorksOnce_AndNotWhenExpiredOrRevoked`, `TryConsumeInvite_Concurrent_OnlyOneWins` (two units of work on the same database), `GetSoftRemovedBefore_ReturnsOnlyOldEnough`.
- [ ] **Step 2:** run the new class; expect compile FAIL.
- [ ] **Step 3:** Implement tables, configurations, mappers, repository, `UnitOfWork.Admin`, then the migration. Check the generated migration only adds what is listed here.
- [ ] **Step 4:** Update the fakes: `FakeStore` gets `RoleList`, `InviteList`, `ServerSetting` (with the same semantics as the repository, including `TryConsumeInvite`); `FakeAuthenticationRepository` and the unit-of-work fake expose `Admin`.
- [ ] **Step 5:** run the whole suite and the integration class; expect PASS. `git add` new files.

### Task 3: Rights and authorization

**Files:**
- Create: `Application/Interfaces/Services/IRightsService.cs`, `Application/Services/RightsService.cs`, `Application/Models/Authentication/UserRights.cs`, `API/Authorization/RightRequirement.cs`, `RightAuthorizationHandler.cs`, `SuperAdminRequirement.cs`, `API/Authorization/PolicyNames.cs`; `Application/Queries/Admin/QueryRightsMine.cs`, `Application/Handlers/Admin/HandlerRightsMine.cs`, `Domain/Responses/Admin/ResponseMyRights.cs`; `API/Controllers/AdminController.cs` (new, `[Route("[controller]")]`, extends `UserControllerBase`)
- Modify: `API/ServiceCollectionExtensions.cs` (`AddApiAuthentication`: register the policies and the user-state check, below), `Application/ServiceCollectionExtensions.cs` (register the service), `Noxy.NET.Test/.../Fakes/FakeRightsService.cs` (new)
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Admin/RightsServiceTest.cs`, `HandlerRightsMineTest.cs`

**Interfaces:**
- Produces:
  - `UserRights(RightEnum Rights, bool IsSuperAdmin)` with `Has(RightEnum)`.
  - `IRightsService.Get(Guid userID, ct) : Task<UserRights>`: `IsSuperAdmin` when the user's normalized email is in `SuperAdminEmailList`, the email is verified, and the state is Active (then `Rights` is every defined right); otherwise the user's role rights, or `None` without a role; `None` for an unknown or removed user.
  - `IRightsService.IsActive(Guid userID, ct) : Task<bool>`: true only for an existing user whose state is Active.
  - Policies in `PolicyNames`: `ManageInvites`, `ManageUsers`, `ManageRoles`, `RemoveUsers`, `ManageUsersOrRemoveUsers`, `ManageUsersOrManageRoles`, `SuperAdmin`. Each is a `RightRequirement(RightEnum anyOf)` (any one of the flags suffices; super admin always passes) or `SuperAdminRequirement`, evaluated by `RightAuthorizationHandler` through `IRightsService` on every request, never from the token.
  - `GET Admin/Rights/Mine` (any signed-in user, `ResponseMyRights(int Rights, bool IsSuperAdmin, string Email, string? RoleName)`) for the header buttons and the admin sidebar's user info.
  - In `AddApiAuthentication`'s `OnTokenValidated`: after the `sub` check, `IRightsService.IsActive(userID)`; if false, `context.Fail("The account is not active.")`. The same check protects the SignalR hub since it uses the same bearer.

- [ ] **Step 1: Failing tests** `RightsServiceTest`: `NoRole_HasNoRights`, `Role_GivesItsRights`, `SuperAdminEmail_VerifiedAndActive_HasEveryRight_IgnoringRole`, `SuperAdminEmail_Unverified_HasNoSuperAdminPower` (falls back to the role), `EmailRemovedFromConfig_LosesPowerAtOnce` (change the options value between two calls), `RemovedUser_HasNothing`, `IsActive_FalseForSoftAndHardRemoved_AndUnknown`. `HandlerRightsMineTest`: returns the service's answer.
- [ ] **Step 2:** run both classes; expect FAIL.
- [ ] **Step 3:** Implement. `RightsService` reads config through `IOptionsMonitor<ConfigRegistration>`, so a changed config applies without a restart where the host reloads it. Register policies with `AddAuthorizationBuilder().AddPolicy(...)` next to the fallback policy.
- [ ] **Step 4:** run the suite; expect PASS. `git add` new files.

### Task 4: The gate, setup key and the two sign-up doors

**Files:**
- Create: `Application/Interfaces/Services/IRegistrationGateService.cs`, `Application/Services/RegistrationGateService.cs`, `Application/Interfaces/Services/IInviteCodeService.cs`, `Application/Services/InviteCodeService.cs` (generate, hash), `Application/Models/Authentication/RegistrationDecision.cs`, `Noxy.NET.Test/.../Fakes/FakeRegistrationGateService.cs`
- Modify: `HandlerAuthenticationSignUp.cs`, `HandlerAuthenticationSignInGoogle.cs`, `HandlerAuthenticationSignIn.cs`, `HandlerAuthenticationRefresh.cs`, `CommandAuthenticationSignUp.cs`, `CommandAuthenticationSignInGoogle.cs`, `RequestSignUp.cs`, `RequestSignInGoogle.cs`, `Application/ServiceCollectionExtensions.cs`; existing unit and integration tests of the four handlers
- Test: `RegistrationGateServiceTest.cs`, `InviteCodeServiceTest.cs`, and the four handler test classes (unit and integration)

**Interfaces:**
- Produces:
  - `RequestSignUp` gains `string? InviteCode` and `string? SetupKey` (both optional, max length 128); `RequestSignInGoogle` gains `string? InviteCode`. The commands carry them, and `PrintMembers` keeps hiding the secrets from logs.
  - `IInviteCodeService`: `string NewCode()` (at least 128 bits of randomness, URL-safe), `string Hash(string code)` (SHA-256 hex, like refresh tokens), compared by the hash, never by the code.
  - `IRegistrationGateService.Admit(IUnitOfWork uow, string normalizedEmail, string? inviteCode, string? setupKey, bool emailIsVerifiedByProvider, ct) : Task<RegistrationDecision>`. `RegistrationDecision(Guid? InviteID, bool IsSuperAdmin, Guid? RoleID)`. Rules, in order:
    1. A super-admin email (`ConfigRegistration.IsSuperAdminEmail`): admitted regardless of mode and invite. If `emailIsVerifiedByProvider` it is verified; otherwise the setup key must be set and equal to `ConfigRegistration.SetupKey` (constant-time comparison, `CryptographicOperations.FixedTimeEquals`), else `SetupKeyRequiredException`; a correct key marks the email verified. Role stays unset.
    2. Otherwise by the saved mode (Closed when none saved or when `SuperAdminEmailList` is empty): `Closed` → `RegistrationClosedException`; `Open` → admitted; `InviteOnly` → no code → `InviteRequiredException`; a code whose hash is unknown, revoked, expired, used, or bound to another email → the same `InvalidInviteException`. The invite is not consumed here; its ID is returned.
    3. The default role (`ServerSetting.DefaultRoleID`) is returned as `RoleID` for admitted ordinary users.
  - Banned accounts: in both handlers, an existing user row whose state is not Active makes sign-up and sign-in throw `AccountBannedException` before anything else (email exists, or a known Google login belongs to it). This must be checked before `EmailAlreadyInUseException`, so a banned email says the same as a banned login.
  - In `HandlerAuthenticationSignUp`: after the duplicate check, call the gate; create the user with `RoleID`, `InviteID`, `IsEmailVerified` as decided; then, in the same unit of work, `TryConsumeInvite(inviteID, user.ID, now)`; a `false` there throws `InvalidInviteException` before commit (the race loser creates no account).
  - In `HandlerAuthenticationSignInGoogle`: the gate runs only in the `existing is null` branch (account creation), with `emailIsVerifiedByProvider: true` (already required above); linking to an existing verified account and signing in with a known login stay ungated, but a non-Active state is refused.
  - `HandlerAuthenticationSignIn` and `HandlerAuthenticationRefresh` refuse a user whose state is not Active with `AuthenticationFailedException` (sign-in) and the same failure the refresh handler uses for a revoked token (refresh), so the response does not reveal that the account is banned.

- [ ] **Step 1: Failing gate tests** `RegistrationGateServiceTest`: `Closed_Refuses_AndSoIsNoSavedModeAndNoSuperAdminConfig`, `Open_Admits`, `InviteOnly_WithoutCode_Requires`, `InviteOnly_WithValidCode_ReturnsInviteID_WithoutConsuming`, `InviteOnly_WrongExpiredRevokedUsedOrOtherEmailCode_AllThrowTheSameException`, `SuperAdminEmail_ByPassword_WithoutKey_Throws`, `...WithWrongKey_Throws`, `...WithKey_VerifiesEmail_InAnyMode`, `SuperAdminEmail_FromGoogle_NeedsNoKey`, `OrdinaryUser_GetsTheDefaultRole`, `SuperAdmin_GetsNoRole`. `InviteCodeServiceTest`: `NewCode_IsUniqueAndLongEnough`, `Hash_IsStableAndNotTheCode`.
- [ ] **Step 2:** run both classes; expect FAIL.
- [ ] **Step 3:** Implement gate and code service; register them.
- [ ] **Step 4: Handler tests** (unit, then integration where the existing test has one): `SignUp_Closed_CreatesNothing`, `SignUp_InviteOnly_WithValidCode_CreatesAccount_ConsumesInvite_AndRecordsTheInvite`, `SignUp_TwoAtOnceWithTheSameCode_CreatesOneAccount` (integration), `SignUp_SuperAdminEmail_WithoutKey_CreatesNothing`, `SignUp_BannedEmail_ThrowsAccountBanned_InEveryMode`, `Google_NewAccount_InviteOnly_NeedsCode_AndEmailMustMatchTheInvite`, `Google_ExistingLogin_Active_SignsInWithoutInvite`, `Google_ExistingLogin_Removed_Refused`, `Google_LinkToExistingVerifiedAccount_NotGated`, `SignIn_RemovedUser_Fails`, `Refresh_RemovedUser_Fails`, plus the existing tests updated for the new constructor and for the saved mode (existing tests that sign up successfully set the mode to Open in the fake store).
- [ ] **Step 5:** Implement the handler changes; run the suite and the integration classes; expect PASS. `git add` new files.

### Task 5: Invites

**Files:**
- Create: `Application/Commands/Admin/CommandInviteCreate.cs`, `CommandInviteRevoke.cs`, `Application/Queries/Admin/QueryInviteList.cs`, `QueryInviteOptions.cs`, handlers in `Application/Handlers/Admin/`, `Application/Requests/Admin/RequestInviteCreate.cs`, `Domain/Responses/Admin/ResponseInvite.cs`, `ResponseInviteCreated.cs`, `ResponseInviteOptions.cs`
- Modify: `API/Controllers/AdminController.cs`
- Test: `HandlerInviteCreateTest.cs`, `HandlerInviteRevokeTest.cs`, `HandlerInviteListTest.cs`, `HandlerInviteOptionsTest.cs`

**Interfaces:**
- Produces (all `[Authorize(Policy = PolicyNames.ManageInvites)]`):
  - `POST Admin/Invites` with `RequestInviteCreate(string Email, int ExpiryMinutes)` → `ResponseInviteCreated(Guid ID, string Code, DateTime TimeExpires)`. The email is normalized (`[EmailAddress]`), the expiry must be one of `InviteExpiryMinutesList` else `InvalidInviteExpiryException`. The code comes from `IInviteCodeService.NewCode()`, only its hash is stored, and the response is the only time the code exists.
  - `GET Admin/Invites` → `List<ResponseInvite>(ID, Email, CreatedByUserID, CreatedByEmail, TimeCreated, TimeExpires, Status, UsedByUserID?, UsedByEmail?)`, newest first, where `Status` is derived from used/revoked/expires and the clock (`TimeProvider`).
  - `GET Admin/Invites/Options` → `ResponseInviteOptions(List<int> ExpiryMinutesList, int DefaultMinutes)`.
  - `POST Admin/Invites/{id}/Revoke`: only a waiting invite; `InviteNotFoundException` for an unknown ID, and a 409-free no-op answer for one that is no longer waiting (idempotent), so the app can retry.
- Creating invites is allowed in every mode (the app hides the button outside Invite-only mode).

- [ ] **Step 1: Failing tests:** create stores a hash and not the code, and returns a code the gate accepts for that email; `Create_RefusesAnExpiryOutsideTheList`; `Create_NormalizesTheEmail`; `List_StatusIsWaitingUsedExpiredRevoked_FromTheClock`; `Revoke_WaitingInvite_ThenTheGateRefusesIt`; `Revoke_UsedInvite_ChangesNothing`; `Options_ReturnTheConfiguredChoices`.
- [ ] **Step 2:** run the four classes; expect FAIL.
- [ ] **Step 3:** Implement the commands, queries, handlers, requests, responses and controller actions.
- [ ] **Step 4:** run the suite; expect PASS. `git add` new files.

### Task 6: Roles, users, default role and registration mode

**Files:**
- Create: `Application/Commands/Admin/CommandRoleCreate.cs`, `CommandRoleUpdate.cs` (name and rights), `CommandRoleDelete.cs`, `CommandUserRoleSet.cs`, `CommandDefaultRoleSet.cs`, `CommandRegistrationModeSet.cs`, `Application/Queries/Admin/QueryRoleList.cs`, `QueryUserList.cs`, `QueryRegistrationMode.cs`, handlers, requests, responses `ResponseRole(ID, Name, int Rights, int UserCount)`, `ResponseUser(ID, Email, RoleID?, RoleName?, State, TimeRemoved?, TimeSoftRemoveEnds?, InvitedByUserID?, InvitedByEmail?, bool IsSuperAdmin)`, `ResponseRegistrationMode(Mode, DefaultRoleID?)`
- Modify: `API/Controllers/AdminController.cs`, `API/Controllers/AuthController.cs` (the public mode endpoint)
- Test: one `Handler*Test.cs` per handler under `Noxy.NET.Test.UnitTest/MediaPlayer/Admin/`

**Interfaces:**
- Produces:
  - `GET Auth/RegistrationMode` (anonymous, auth rate limit) → `ResponseRegistrationMode(Mode)` only (no role). `PUT Admin/Registration/Mode` (`SuperAdmin` policy) sets it.
  - Roles: `GET Admin/Roles` (`ManageUsersOrManageRoles`), `POST Admin/Roles`, `PUT Admin/Roles/{id}`, `DELETE Admin/Roles/{id}` (`ManageRoles`).
  - Users: `GET Admin/Users` (`ManageUsersOrRemoveUsers`), `PUT Admin/Users/{id}/Role` (`ManageUsers`), `GET/PUT Admin/Registration/DefaultRole` (`ManageUsers`; reading the default role also belongs to the Users point, so both the read and write use `ManageUsers`).
  - Rules, enforced in the handlers from `IRightsService.Get(callerID)` (never from the app):
    - A role can only contain rights its editor holds (`(requested & ~editor.Rights) != 0` → `InvalidRoleOperationException`); a super admin holds every right.
    - You cannot edit (name or rights) or delete the role you hold, and you cannot assign yourself a role (`InvalidRoleOperationException`), also not by being the target of the default role change.
    - You can only assign, or set as default, a role whose rights are all within your own.
    - Deleting a role that has users or is the default role → `RoleInUseException`.
    - Role names are trimmed, 1-50 characters, unique ignoring case (`RoleNameInUseException`).
    - A super admin's role is ignored for rights; assigning one to a super admin is allowed and has no effect.
    - `Users` list marks `IsSuperAdmin` from config, and `TimeSoftRemoveEnds = TimeRemoved + grace` for soft removed users.

- [ ] **Step 1: Failing tests** for each rule above (one test per rule, named after it), and `GetUserList_ShowsInviter_AndSoftRemoveEndDate`, `SetRegistrationMode_PersistsIt`, `RegistrationMode_Public_ReturnsOnlyTheMode`.
- [ ] **Step 2:** run the new classes; expect FAIL.
- [ ] **Step 3:** Implement handlers, requests, responses and the controller actions with the policies listed. The anonymous mode action is the only new anonymous endpoint.
- [ ] **Step 4:** run the suite; expect PASS. `git add` new files.

### Task 7: Removing users

**Files:**
- Create: `Application/Commands/Admin/CommandUserSoftRemove.cs`, `CommandUserRestore.cs`, `CommandUserHardRemove.cs`, handlers, `Application/Interfaces/Services/IUserDataRemovalService.cs`, `Application/Services/UserDataRemovalService.cs`, `Application/BackgroundServices/SoftRemoveService.cs`, `Noxy.NET.Test/.../Fakes/FakeUserDataRemovalService.cs`
- Modify: `API/Controllers/AdminController.cs`, `Application/ServiceCollectionExtensions.cs` and the API `Program.cs` (register the hosted service)
- Test: handler tests, `UserDataRemovalServiceTest.cs`, `SoftRemoveServiceTest.cs`

**Interfaces:**
- Produces (all `[Authorize(Policy = PolicyNames.RemoveUsers)]`): `POST Admin/Users/{id}/SoftRemove`, `POST Admin/Users/{id}/Restore`, `POST Admin/Users/{id}/HardRemove`.
  - Soft remove: state `SoftRemoved`, `TimeRemoved = now`, all refresh tokens revoked, unused invites of that user revoked. Data stays.
  - Restore: only from `SoftRemoved` (not from `HardRemoved`): state `Active`, `TimeRemoved = null`.
  - Hard remove (also from `SoftRemoved`): `IUserDataRemovalService.Remove(userID)` deletes the user's data, then the row is set to `HardRemoved` with the password hash cleared, refresh tokens deleted, role cleared; email, external logins, the ban state and invite records stay (the user keeps the row so the inviter tree and the ban survive).
  - Rules: you cannot remove yourself or a super admin (`ForbiddenException`); an unknown user is `UserNotFoundException`; removing an already hard removed user is a no-op.
  - `IUserDataRemovalService.Remove(Guid userID, ct)`: deletes everything the user owns: files in the library and staging folders and album art through the storage services, then the database rows (media files, playlists, lyrics, metadata items, settings, upload jobs, sync/device records). List every table with a `UserID` first (grep `UserID` in `Persistence/Tables`) so none is missed. It must be safe to run again after a failure halfway (deleting something already gone is fine), and it deletes the database rows last, after the files.
  - `SoftRemoveService` (hosted): once at start and then each `Cleanup:IntervalHours`, hard removes every user soft removed longer than `SoftRemoveGraceDays` (uses `GetSoftRemovedBefore`); one failing user is logged and the others continue; a failed run does not stop the host (mirror `CleanupService`: public `RemoveExpired(ct)` with a try-wrapper for the schedule).

- [ ] **Step 1: Failing tests:** `SoftRemove_BlocksSignInAndTheBearer_AndRevokesTokens` (via the fakes: `IsActive` false, refresh refused), `SoftRemove_KeepsData`, `Restore_ReactivatesASoftRemovedUser_NotAHardRemovedOne`, `HardRemove_DeletesDataAndPassword_KeepsEmailLoginsAndBan`, `HardRemove_ThenSignUpWithTheSameEmailOrGoogleLogin_IsRefused`, `Remove_Self_Refused`, `Remove_SuperAdmin_Refused`, `Remove_RevokesUnusedInvitesOfTheUser_AndKeepsUsedOnes`, `HardRemove_RetryAfterAFailureHalfway_Finishes`, `SoftRemoveService_RemovesOnlyThoseOlderThanTheGracePeriod`, `SoftRemoveService_OneFailureDoesNotStopTheOthers`.
- [ ] **Step 2:** run the new classes; expect FAIL.
- [ ] **Step 3:** Implement handlers, the removal service and the hosted service, and register them. Test the removal service against the integration database with real rows for each table found in the grep.
- [ ] **Step 4:** run the suite and the integration classes; expect PASS. `git add` new files.

### Task 8: Authorization wiring check

**Files:**
- Test: `Noxy.NET.Test.IntegrationTest/MediaPlayer/Api/AdminAuthorizationTest.cs` (see how the existing `Api` tests host the API)

- [ ] **Step 1:** Write the tests: every `AdminController` action refuses an anonymous call (401), refuses a signed-in user without the right (403), and succeeds with the right; `Auth/RegistrationMode` answers anonymously; `Admin/Rights/Mine` answers any signed-in user; a user with a role holding only `ManageInvites` gets 403 on Users, Roles and Registration actions; the registration mode change needs a super admin even for a user holding every right through a role; a soft removed user's still valid bearer token gets 401.
- [ ] **Step 2:** run the class; fix what the wiring misses (a missing policy on an action is the likely failure).
- [ ] **Step 3:** run the whole suite and all integration tests; expect PASS. `git add` new files.

### Task 9: The app keeps working (code step only)

The server is closed by default, so the app's sign-up must pass an invite code the moment this plan lands. The dialog itself is part of the app plan; this task is the minimum so nothing breaks.

**Files:**
- Modify: `Presentation/Interfaces/Services/IAuthApiClient.cs` and its implementation (`SignUp(email, password)` and the Google call gain an optional `inviteCode`, and `SignUp` an optional `setupKey`), `Noxy.NET.Test/.../Fakes/FakeAuthApiClient.cs`, the sign-up and Google sign-in services that call them (find with grep `SignUp` in `Presentation`), and `Presentation` tests that construct the requests
- Test: the existing auth service tests, plus `SignUp_SendsTheInviteCode_WhenGiven`

- [ ] **Step 1:** Failing test `SignUp_SendsTheInviteCodeAndSetupKey_WhenGiven` (and `...OmitsThemWhenNull`) on the auth service test class.
- [ ] **Step 2:** Add the optional parameters through the layers; defaults keep every current call site compiling. Do not change any screen here.
- [ ] **Step 3:** run the suite; expect PASS. `git add` new files. Say in the summary that the app can sign up again only in Open mode or with a code until the app plan's dialog is built.
