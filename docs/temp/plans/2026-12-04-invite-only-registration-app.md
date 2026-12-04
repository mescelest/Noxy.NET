# Invite-only registration: app Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The invite-code step at sign-up, two icon buttons in the header (admin panel page, invite dialog), and the admin page with its sidebar (Users, Roles, Registration).

**Architecture:** An `IAdminService` in Presentation wraps the admin calls of the server. A Fluxor `FeatureRightsState` holds the signed-in user's rights (from `GET Admin/Rights/Mine`) and the registration mode (from the anonymous `GET Auth/RegistrationMode`); the header buttons and the admin menu read it. Pages only compose components (`Admin.razor` composes `AdminLayout`, whose sidebar `AdminSidebar` lists the menu points and whose content is the selected section component). The invite step is one dialog component, `InviteCodeDialog`, used by the sign-up form and by the Google sign-in.

**Tech Stack:** .NET 10, MAUI Blazor Hybrid, Fluxor, xUnit v3 (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*SomeTest"`; `dotnet test` is refused).

**Spec:** `docs/specs/mediaplayer/2026-12-04-invite-only-registration-design.md`
**Depends on:** `docs/temp/plans/2026-12-04-invite-only-registration-server.md` (all its tasks; the endpoints, response shapes and error `code` extension named below are defined there).

## Global Constraints

- Never commit (project memory): `git add` new files instead.
- One class per file, no magic strings, texts in `AppTexts` (App) or `PresentationTexts` (Presentation); follow `docs/UI-GUIDE.md`, reuse existing controls (`Dialog`, `Button`, `WebForm`, `InputGroupText`, `TabSet`, `MetadataCheckList`-style lists), fixed row heights.
- Components: no outer margin on the root; no inline logic (ternaries, `&&`, arg-lambdas) in Razor markup (properties and handler methods); required parameters use `[EditorRequired]` only; optional bool/enum/int parameters are nullable with a `*Current` property; lowercase kebab-case CSS classes; pages only compose components, no CSS/JS beside a page; no new CSS variables without asking.
- Data attributes: pass the bool, CSS selects `[data-x]`; `aria-*` is text for screen readers only.
- The server enforces every right; the app only hides what the user cannot use. A 403 from a hidden-but-called action shows its message in a toast.
- Run the whole unit test suite at the end of each task that changes C# (a few seconds). Razor and CSS can only be compile-checked: build the App into a scratch folder with SDK 10 (see memory `reference_running-tests-and-app-build`) and hand-check the behaviours named in the task.

## Review Focus

- Sign-up by email in Invite-only mode asks for the code first; Open mode never asks; a wrong code keeps the dialog open with one generic message (Task 3).
- Google sign-in (one button for sign-in and sign-up) asks for a code only when the server answers `invite-required`, and then reuses the same Google token, so the user does not pick the Google account twice (Task 3).
- The admin panel button is hidden for a user who holds only `ManageInvites`; the invite button is hidden outside Invite-only mode and for users without `ManageInvites` (Task 4).
- The admin page opens on the first menu point the user holds, and a menu point never shows without its right (Task 5).
- Rights re-read after sign-in and after the user's own role may have changed (a changed role of the signed-in user is only known on a re-read; do it on page focus of the admin page and on sign-in) (Task 2).

---

### Task 1: API calls and error codes in Presentation

**Files:**
- Modify: `Presentation/Exceptions/ApiException.cs` (add `string? Code`), the place that builds `ApiException` from a problem response (grep `new ApiException(` and `new(` in `ApiClient`/`AuthApiClient`; read the `code` extension from the problem details), `Presentation/Interfaces/Services/IApiClient.cs` + `Services/ApiClient.cs`, `IAuthApiClient.cs` + implementation, `Noxy.NET.Test/.../Fakes/FakeApiClient.cs`, `FakeAuthApiClient.cs`
- Create: `Presentation/Declarations/ApiErrorCodes.cs` (the five codes of the server plan, Task 1), `Presentation/Interfaces/Services/IAdminService.cs`, `Presentation/Services/AdminService.cs`, `Noxy.NET.Test/.../Fakes/FakeAdminService.cs`; register in `Presentation/ServiceCollectionExtensions.cs`
- Test: `Noxy.NET.Test/.../ApiExceptionTest.cs` (or the existing API client test class), `AdminServiceTest.cs`

**Interfaces:**
- Produces:
  - `ApiException.Code`; helpers `bool IsInviteRequired`, `IsInviteInvalid`, `IsSetupKeyInvalid`, `IsRegistrationClosed`, `IsAccountBanned` (compare to `ApiErrorCodes`).
  - `IAuthApiClient.GetRegistrationMode() : Task<RegistrationModeEnum>` (anonymous call; the enum is the shared Domain enum already referenced by the app through the responses).
  - `IApiClient` calls and `IAdminService` methods with the same names, mirroring the server routes: `GetMyRights`, `GetInviteOptions`, `GetInviteList`, `CreateInvite(email, expiryMinutes)`, `RevokeInvite(id)`, `GetUserList`, `SetUserRole(userID, roleID?)`, `GetRoleList`, `CreateRole(name, rights)`, `UpdateRole(id, name, rights)`, `DeleteRole(id)`, `GetDefaultRole`/`SetDefaultRole(roleID?)`, `SetRegistrationMode(mode)`, `SoftRemoveUser(id)`, `RestoreUser(id)`, `HardRemoveUser(id)`. The service adds nothing but the one place the UI calls (throws `ApiException`/`HttpRequestException` as the other services do).

- [ ] **Step 1: Failing tests:** `ApiException_ReadsTheCodeFromTheProblemDetails` (and null when the server sent none), `IsInviteRequired_TrueOnlyForThatCode`, `AdminService_CallsTheApiClientForEachAction_WithItsArguments` (one test per method group), `AuthApiClient_GetRegistrationMode_ReadsTheMode`.
- [ ] **Step 2:** run the new classes; expect FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** run the suite; expect PASS. `git add` new files.

### Task 2: Rights and registration mode state

**Files:**
- Create: `Presentation/Features/Rights/FeatureRightsState.cs`, `ActionRightsLoad.cs`, `ActionRightsLoaded.cs`, `ActionRightsFailed.cs`, `FeatureRightsReducers.cs`, `FeatureRightsEffects.cs` (look at `Features/Session` and `Features/PlaylistList` for how a loaded list, its effect and the failed case are written), `Presentation/Models/RightSet.cs` (wraps the `int` mask)
- Modify: the place the app starts after sign-in (`IAppStartupService.Connect`; grep) to dispatch `ActionRightsLoad` and clear the state on sign-out (`ActionSessionChanged`)
- Test: `FeatureRightsReducersTest.cs`, `FeatureRightsEffectsTest.cs`, `RightSetTest.cs`

**Interfaces:**
- Produces:
  - `RightSet`: `Has(RightEnum)`, `HasAny()`, and `bool HasPanelRight` (any of `ManageUsers`, `ManageRoles`, `RemoveUsers`, or super admin; **not** `ManageInvites`), `bool CanInvite` (`ManageInvites` or super admin).
  - `FeatureRightsState(RightSet Rights, bool IsSuperAdmin, string Email, string? RoleName, RegistrationModeEnum Mode, bool IsLoaded)` with computed `ShowAdminButton` (`HasPanelRight`) and `ShowInviteButton` (`CanInvite && Mode == InviteOnly`).
  - `ActionRightsLoad` runs `GetMyRights` and `GetRegistrationMode`; offline or failing keeps the previous state (buttons stay as they were) and does not toast; sign-out resets to nothing.

- [ ] **Step 1: Failing tests:** `RightSet_ManageInvitesAlone_HasNoPanelRight`, `RightSet_AnyOfUsersRolesRemove_HasPanelRight`, `RightSet_SuperAdmin_HasEverything`, `State_ShowInviteButton_OnlyInInviteOnlyAndWithTheRight`, `Reducer_Loaded_SetsRights`, `Reducer_SignOut_Clears`, `Effect_Load_CallsBothEndpoints_AndKeepsStateOnFailure`.
- [ ] **Step 2:** run; expect FAIL. **Step 3:** implement; wire the dispatch. **Step 4:** run the suite; expect PASS. `git add` new files.

### Task 3: The invite step at sign-up

**Files:**
- Create: `App/Components/Dialogs/InviteCodeDialog.razor` (+ `.razor.css`), `Presentation/Models/FormModel/FormModelInviteCode.cs`
- Modify: `Presentation/Interfaces/Services/ISessionService.cs` + `Services/SessionService.cs` (and the Google sign-in service it uses), `App/Components/Forms/FormSignUp.razor`, `App/Components/Login.razor`, `Presentation/Interfaces/Services/IAuthApiClient.cs` implementation (already extended in server plan Task 9), `AppTexts.resx` + `AppTexts.Designer.cs`, `Noxy.NET.Test/.../Fakes/FakeGoogleSignInService.cs`
- Test: `SessionServiceTest.cs` (existing, add cases)

**Interfaces:**
- Consumes: Task 1 (`ApiException.IsInviteRequired`, `GetRegistrationMode`).
- Produces:
  - `ISessionService.SignUp(email, password, inviteCode = null, setupKey = null)`; `SignInWithGoogle(inviteCode = null, ct)`: with a code, it **reuses the Google ID token of the previous attempt** (kept in memory only, cleared when the sign-in succeeds, fails for another reason, or the user cancels), so retrying with a code does not open the Google account picker again.
  - `InviteCodeDialog` parameters: `Open`/`OpenChanged`, `string? Message`, `EventCallback<string> OnSubmit` (the entered code) and the same dialog is used for the setup key with a different `Title`/`Label` parameter (`[EditorRequired] Title`, `[EditorRequired] Label`). It shows `Message` (the generic failure) under the field and keeps itself open until the owner closes it or `OnSubmit` ends without an exception (the owner closes it).
  - Sign-up by email, `FormSignUp`: on submit, read the mode (`GetRegistrationMode`, once per submit). `Open`: sign up as now. `InviteOnly`: open the dialog first, then sign up with the entered code. `Closed`: toast the closed message without sending. If the server answers `invite-required` anyway (the mode changed), open the dialog; `invite-invalid` keeps it open with the message; `setup-key-invalid` opens the dialog titled for the setup key; `registration-closed` and `account-banned` toast their messages.
  - Google, `Login.SignInGoogle`: runs as now; on `invite-required` it opens the dialog and calls `SignInWithGoogle(code)`; `invite-invalid` keeps it open with the message; a banned or closed answer toasts. Closing the dialog without a working code rejects the login: the stored Google token is dropped, nothing is created, `SignInWithGoogle` returns false as for a cancelled Google sign-in, and the user stays on the sign-in screen (a neutral toast, "Sign-in cancelled", no error). The same holds for the email sign-up: closing the dialog sends nothing. An existing user never sees the dialog, because the server only asks for a code when it would create an account.
  - Texts: a title and label for the invite code and for the setup key, the generic invalid-code message ("The invite is not valid."), and the closed and banned messages. UI text says "invite".

- [ ] **Step 1: Failing tests** in `SessionServiceTest`: `SignUp_PassesTheInviteCodeAndSetupKey`, `SignInWithGoogle_WithCode_ReusesTheTokenOfTheFirstAttempt_WithoutAskingGoogleAgain`, `SignInWithGoogle_ForgetsTheToken_AfterSuccess`, `SignInWithGoogle_ForgetsTheToken_AfterAnotherFailure`, `SignInWithGoogle_Cancelled_ReturnsFalse_AndForgetsTheToken`, `SignInWithGoogle_DialogClosedWithoutACode_ReturnsFalse_AndCreatesNothing`, `SignInWithGoogle_ThenWrongCode_ThenRightCode_SignsIn`.
- [ ] **Step 2:** run `-class "*SessionServiceTest"`; expect FAIL.
- [ ] **Step 3:** Implement the session service changes.
- [ ] **Step 4:** Build `InviteCodeDialog` and change `FormSignUp` and `Login` as above. Move the decision "what does this ApiException mean at sign-up" out of the Razor into a small tested class `SignUpFailure` in Presentation (`From(ApiException) : SignUpFailureEnum { NeedsInvite, InviteInvalid, NeedsSetupKey, Closed, Banned, Other }`) with `SignUpFailureTest`.
- [ ] **Step 5:** run the suite; compile-check the App. Hand-check: Open mode signs up with no dialog; Invite-only asks for the code and a wrong code says "The invite is not valid."; Closed says so; Google as an existing user signs in with no dialog.

### Task 4: The two header buttons and the invite dialog

**Files:**
- Create: `App/Components/Dialogs/InviteDialog.razor` (+ `.razor.css`), `App/Components/Admin/InviteRow.razor` (+ css), `App/Components/Layouts/HeaderRightsButtons.razor` (+ css), `Presentation/Models/FormModel/FormModelInvite.cs`, `Presentation/Models/InviteListModel.cs`
- Modify: `App/Components/Scaffolding/HeaderElement.razor` (add `<HeaderRightsButtons/>` in the right group, before `connection-status`), `AppTexts.resx` + `AppTexts.Designer.cs`
- Test: `InviteListModelTest.cs`, `FormModelInviteTest.cs`

**Interfaces:**
- Consumes: Tasks 1, 2.
- Produces:
  - `HeaderRightsButtons`: two icon `Button`s (`IsIcon`, outline, like the sidebar toggle). The admin panel button (`admin_panel_settings` icon, `aria-label`) is rendered only when `ShowAdminButton` and links to `admin` (a `NavLink`-styled button or `Navigation.NavigateTo`). The invite button (`person_add` icon) is rendered only when `ShowInviteButton` and opens `InviteDialog`. No logic in the markup: `ShowAdminButton` and `ShowInviteButton` come from the state through properties.
  - `InviteDialog` (built like `MetadataItemDialog` with its artists): a top row to add (email field and an expiry select with the server's choices from `GetInviteOptions`, the default preselected, shown as "10 minutes", "1 hour", "1 day", "7 days" via a formatter that turns minutes into the largest whole unit), an Add button, then the list of `InviteRow`s (email, status, who used it, a Revoke button for waiting ones). After Add, the code is shown once in a highlighted row with a Copy button (clipboard through the existing clipboard service if any, else `Clipboard.Default` behind an interface and a fake), cleared when the dialog closes or another invite is added. The dialog reloads the list on open and after add and revoke; load failure shows the message inside the dialog; add and revoke failures toast.
  - `InviteListModel`: sorts as the server returns, `StatusTextOf(invite)`, and `ExpiryChoiceList(options)` returning `(minutes, text)` pairs; `FormModelInvite` validates the email.

- [ ] **Step 1: Failing tests:** `ExpiryChoiceList_FormatsMinutesAsTheLargestWholeUnit` (10 → "10 minutes", 60 → "1 hour", 1440 → "1 day", 10080 → "7 days", 90 → "90 minutes"), `ExpiryChoiceList_PreselectsTheServerDefault`, `StatusText_PerStatus`, `FormModelInvite_RejectsABadEmail`.
- [ ] **Step 2:** run; expect FAIL. **Step 3:** implement the models, then the three components and the header change; texts in `AppTexts`.
- [ ] **Step 4:** run the suite; compile-check the App. Hand-check with two accounts: a role with only `ManageInvites` sees the invite button (Invite-only mode) and no admin button; a role with `ManageUsers` sees the admin button and no invite button; the invite button disappears when the mode is switched to Open; the code is shown once and is accepted by the sign-up dialog of Task 3 for that email only.

### Task 5: The admin page, its sidebar and the menu

**Files:**
- Create: `App/Pages/Admin.razor` (`@page "/admin"` and `@page "/admin/{Section}"`; composes only), `App/Components/Admin/AdminLayout.razor` (+ css; takes the sidebar and the content, modelled on `OrganiseLayout` and its collapse behaviour on narrow windows; copy its structure rather than changing `OrganiseLayout`), `AdminSidebar.razor` (+ css: the user info on top, then the menu points as `NavLink`s like `OrganiseSidebar`/the main sidebar), `AdminUserInfo.razor`, `AdminSectionHost.razor` (picks the section component), `Presentation/Models/AdminSection.cs`, `Presentation/Enums/AdminSectionEnum.cs` (`Users, Roles, Registration`)
- Modify: `AppTexts.resx` + `AppTexts.Designer.cs`
- Test: `AdminSectionTest.cs`

**Interfaces:**
- Consumes: Task 2 state.
- Produces:
  - `AdminSection.ListFor(RightSet rights, bool isSuperAdmin) : List<AdminSectionEnum>` in the right list order: `Users` when `ManageUsers` or `RemoveUsers`; `Roles` when `ManageRoles`; `Registration` for super admins only. `AdminSection.FirstFor(...)` is the first of the list or null.
  - `Admin.razor`: with no `Section`, redirects (replace) to the first section; with a section the user does not hold, shows the not-found message like `MetadataFilePage`; a user with no sections (`FirstFor` null) is sent home. The sidebar shows `AdminUserInfo` (email, role name or "Super admin") and one `NavLink` per section; the content is the section component for the route. On a narrow window the sidebar collapses like Organise's side column.
  - The page re-reads the rights (`ActionRightsLoad`) when it opens, so a role change made while the page was closed is respected.
  - Sections are not built yet: `AdminSectionHost` renders an empty placeholder per section that Tasks 6-8 replace.

- [ ] **Step 1: Failing tests:** `ListFor_UsersWhenManageUsersOrRemoveUsers`, `ListFor_RolesOnlyWithManageRoles`, `ListFor_RegistrationOnlyForSuperAdmin`, `ListFor_ManageInvitesOnly_IsEmpty`, `FirstFor_FollowsTheRightListOrder`, `ListFor_SuperAdmin_HasAllThree`.
- [ ] **Step 2:** run; expect FAIL. **Step 3:** implement the model and enum. **Step 4:** build the page and components.
- [ ] **Step 5:** run the suite; compile-check the App. Hand-check: `/admin` redirects to the first held section; a hand-typed section the user lacks shows not-found; a user with only `ManageInvites` who types `/admin` is sent home.

### Task 6: The Users section

**Files:**
- Create: `App/Components/Admin/AdminUsers.razor` (+ css), `AdminUserRow.razor` (+ css), `AdminDefaultRole.razor` (+ css), `Presentation/Models/AdminUserListModel.cs`, `Presentation/Models/UserRemovalModel.cs`
- Modify: `AdminSectionHost.razor`, `AppTexts.resx` + `AppTexts.Designer.cs`
- Test: `AdminUserListModelTest.cs`, `UserRemovalModelTest.cs`

**Interfaces:**
- Consumes: Tasks 1, 5 and `ConfirmActionDialog` for removals.
- Produces:
  - A table of users (fixed row height): email, role (a select of the roles when the caller holds `ManageUsers`, plain text otherwise; the caller's own row is read-only; a super admin's role cell is read-only and says "Super admin"), state ("Active", "Removed, deleted <date>", "Banned"), invited by. The default role control sits above the table, shown to `ManageUsers` holders: a select of roles (and "No role"), each limited to the roles within the caller's own rights (the server enforces it; the app filters by `(role.Rights & ~mine) == 0`).
  - `RemoveUsers` holders get a row menu (`RowMenuButton`): Soft remove (when Active), Restore (when SoftRemoved), Hard remove (when Active or SoftRemoved). Soft and hard each go through `ConfirmActionDialog` with its own text (hard says it deletes the user's data at once and cannot be undone). Rows of the caller and of super admins have no removal actions.
  - `AdminUserListModel`: `RoleChoicesFor(caller rights, roles)`, `CanEditRole(row, callerID)`, `StateTextOf(row)`; `UserRemovalModel`: `ActionsFor(row, callerID, rights)` returning the allowed actions.
  - After any change the list reloads; a failed call toasts the server message.

- [ ] **Step 1: Failing tests:** `RoleChoices_AreOnlyRolesWithinTheCallersRights`, `CanEditRole_NotForSelfOrSuperAdmin`, `StateText_PerState`, `ActionsFor_ActiveUser_SoftAndHard`, `ActionsFor_SoftRemoved_RestoreAndHard`, `ActionsFor_HardRemoved_None`, `ActionsFor_SelfOrSuperAdmin_None`, `ActionsFor_WithoutRemoveUsers_None`.
- [ ] **Step 2:** run; expect FAIL. **Step 3:** implement the models and components.
- [ ] **Step 4:** run the suite; compile-check. Hand-check each action against a second account, including that a soft removed account is signed out on its next request and can sign in again after Restore.

### Task 7: The Roles section

**Files:**
- Create: `App/Components/Admin/AdminRoles.razor` (+ css), `AdminRoleDialog.razor` (+ css: name and one checkbox per right, built like `MetadataItemDialog`), `Presentation/Models/AdminRoleModel.cs`, `Presentation/Models/FormModel/FormModelRole.cs`
- Modify: `AdminSectionHost.razor`, `AppTexts.resx` + `AppTexts.Designer.cs`
- Test: `AdminRoleModelTest.cs`

**Interfaces:**
- Produces: a list of roles (name, rights as short chips, user count) with Add, Edit and Delete (Delete through `ConfirmActionDialog`). In the dialog a right the caller does not hold is shown disabled; the caller's own role is read-only (no Edit or Delete); a role with users or the default role disables Delete with a hint (the server also refuses).
- `AdminRoleModel.RightChoices(callerRights)` (which checkboxes are enabled), `CanEdit(role, callerRoleID)`, `CanDelete(role, defaultRoleID, callerRoleID)`, `RightTextList(role)`.

- [ ] **Step 1: Failing tests:** `RightChoices_DisableRightsTheCallerLacks`, `CanEdit_NotTheCallersOwnRole`, `CanDelete_NotWithUsers_NotTheDefault_NotOwn`, `RightTextList_ListsTheNamesInTheRightOrder`.
- [ ] **Step 2:** run; expect FAIL. **Step 3:** implement. **Step 4:** run the suite; compile-check; hand-check create, edit, delete and each refusal.

### Task 8: The Registration section

**Files:**
- Create: `App/Components/Admin/AdminRegistration.razor` (+ css), `Presentation/Models/RegistrationModeChoice.cs`
- Modify: `AdminSectionHost.razor`, `AppTexts.resx` + `AppTexts.Designer.cs`
- Test: `RegistrationModeChoiceTest.cs`

**Interfaces:**
- Produces: a radio group of the three modes with a short description each (Open: anyone can sign up; Invite only: a valid invite is needed; Closed: nobody can sign up), saved on change through `SetRegistrationMode`, then `ActionRightsLoad` so the header invite button follows. The current mode comes from the state. A failed save toasts and restores the previous choice.
- `RegistrationModeChoice.ListAll()` returns `(mode, title, description)` for the three modes.

- [ ] **Step 1: Failing test:** `ListAll_HasThreeModes_InTheOrderClosedInviteOnlyOpen` (the safe default first).
- [ ] **Step 2:** run; expect FAIL. **Step 3:** implement. **Step 4:** run the suite; compile-check; hand-check that switching the mode shows or hides the invite button for a `ManageInvites` holder after the next rights load.

### Task 9: Whole-feature check

- [ ] **Step 1:** Run the whole unit and integration suites; expect PASS.
- [ ] **Step 2:** Build the App into a scratch folder (SDK 10); expect no warnings from the new files.
- [ ] **Step 3:** Hand-check the end to end with a fresh server: no config → sign-up says closed; with a super-admin email and setup key → the owner signs up (dialog asks for the setup key), the Registration section appears, mode set to Invite only; the owner creates a role with `ManageInvites`, sets it as default, invites an email, the invitee signs up with the code, gets the invite button but not the admin button; the owner soft removes and restores the invitee, then hard removes them, and the same email can no longer sign up.
- [ ] **Step 4:** Add a "Built" section to the spec (what was built, what differs from the design) and delete both plans and any ledgers, as `CLAUDE.md` says for a finished plan.
