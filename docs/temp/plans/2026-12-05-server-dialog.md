# Server Address Picker Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The login screen's server select becomes an autosuggest input that checks the typed address as you type, saves a new server only after a successful sign-in or sign-up, and the manage dialog becomes a row list (click to switch, ⋮ menu for Edit and Delete).

**Architecture:** A new anonymous `GET /Auth/Status` identifies a Noxy MediaPlayer server. `IAuthApiClient.Probe(address)` asks it. `IServerAddressStorage` gets a *trying* address (in use, not in the saved list) that `SessionService` confirms after a successful sign-in. `ServerPicker` and `ServerManageDialog` are rebuilt on those.

**Tech Stack:** ASP.NET Core API, `Presentation` (plain library), MAUI Blazor Hybrid App, `Noxy.NET.UI.Shared` (`InputGroupAutosuggest`), xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-12-05-server-dialog-design.md`

## Global Constraints

- Project rules: never commit (new files get `git add`); one class per file; CSS classes lowercase kebab-case; before any `*.razor.css` invoke `blazor-scoped-css`; no new CSS variable; no inline logic (ternaries, `&&`) in Razor markup, use named members; no outer margin on a component root; `[EditorRequired]` only for required parameters; no `Async` suffix without a sync twin; switches list every case and throw for impossible ones; pre-production, so no compat shims. UI text goes through `AppTexts` (`.resx` and `.Designer.cs` both edited) or `PresentationTexts`.
- Tests: from `Noxy.NET.Test/Noxy.NET.Test.UnitTest`, `dotnet run -- -class <ClassName>`. The App compiles with SDK 10 from a scratch folder holding `global.json` `{"sdk":{"version":"10.0.404","rollForward":"disable"}}` (never in the repo); build into a scratch output folder.
- The debounce (500 ms) and probe timeout (5 s) are constants in `PresentationConstants`, my call; they are not user settings.
- The check informs and never disables the sign-in buttons.

## Review Focus

- The probe runs on every typed address: `GET /Auth/Status` must not be under the Auth rate limit (task 1 test), or typing locks the user out of signing in.
- A typed address that answers with some other web server (no or wrong `name`) is Unreachable, not Reachable (task 2 tests).
- A failed sign-in, a failed sign-up and a cancelled Google sign-in leave the saved list unchanged (task 4 tests).
- Text that is empty or not a valid address: no probe call, state Invalid, no address in use (task 5 tests).
- A newer keystroke cancels the older check; a superseded check never overwrites the newer result (task 5 test).
- Typing an address that is already saved switches to it as `SetAddress` would, with nothing "trying" (task 3 test on the fake).

---

### Task 1: `GET /Auth/Status`

**Files:**
- Create: `Noxy.NET.MediaPlayer.Domain/Responses/Authentication/ResponseServerStatus.cs`
- Modify: `Noxy.NET.MediaPlayer.API/Controllers/AuthController.cs`
- Test: the integration test project, next to the existing Auth endpoint tests (find them with `grep -rl "RegistrationMode" Noxy.NET.Test`).

**Interfaces:**
- Produces: `public sealed record ResponseServerStatus { public const string Identity = "Noxy.NET.MediaPlayer"; public string Name { get; init; } = Identity; }` and `GET /Auth/Status` returning it, anonymous, no rate limit.

- [ ] **Step 1:** Write the failing test `GetStatus_Anonymous_ReturnsIdentity`: an unauthenticated `GET /Auth/Status` is `200` with `name == "Noxy.NET.MediaPlayer"`; and `GetStatus_ManyRequests_AreNotRateLimited`: more requests than the Auth policy allows (read `ApiConstants.RateLimitPolicyAuth`'s limit) are all `200`. Run them: they fail with `404`.
- [ ] **Step 2:** Add `ResponseServerStatus` and `[HttpGet("Status")] [DisableRateLimiting] public ActionResult<ResponseServerStatus> GetStatus()` in `AuthController` (the class-level `[EnableRateLimiting]` is overridden by `[DisableRateLimiting]` on the action).
- [ ] **Step 3:** Run the integration tests of the two names: pass. `git add` the new file.

### Task 2: `IAuthApiClient.Probe`

**Files:**
- Modify: `Presentation/Interfaces/Services/IAuthApiClient.cs`, `Presentation/Services/AuthApiClient.cs`, `Presentation/PresentationConstants.cs`
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/AuthApiClientTest.cs` (follow its handler pattern)

**Interfaces:**
- Produces: `Task<bool> Probe(string address, CancellationToken cancellationToken = default)` on `IAuthApiClient`; `PresentationConstants.ProbeTimeoutSeconds = 5`, `PresentationConstants.ServerCheckDelayMilliseconds = 500`.

- [ ] **Step 1:** Write failing tests in `AuthApiClientTest`: `Probe_ServerAnswersIdentity_ReturnsTrue`; `Probe_OtherName_ReturnsFalse`; `Probe_NotJson_ReturnsFalse`; `Probe_NotSuccess_ReturnsFalse`; `Probe_ConnectionFails_ReturnsFalse`; `Probe_TimesOut_ReturnsFalse` (handler that never answers, a short timeout is not injectable, so test with an already-expired token: returns false, not throws); `Probe_RequestsTheGivenAddress_NotTheStoredOne` (the handler sees `{address}/Auth/Status`, and the fake storage's address is untouched). Run: fail to compile.
- [ ] **Step 2:** Implement `Probe`: `GET {address}/Auth/Status` with a linked token that cancels after `ProbeTimeoutSeconds`; true only for a success whose body has `name == ResponseServerStatus.Identity`; any `HttpRequestException`, `TaskCanceledException`, `OperationCanceledException` or `JsonException` is `false`. An address that is not normalised is the caller's job.
- [ ] **Step 3:** Run `AuthApiClientTest`: pass.

### Task 3: Trying address in storage

**Files:**
- Modify: `Presentation/Interfaces/Stores/IServerAddressStorage.cs`, `App/Stores/PreferencesServerAddressStorage.cs`, `Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeServerAddressStorage.cs`
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeServerAddressStorageTest.cs` if the fake has none (the MAUI implementation cannot be unit tested; the fake carries the contract and the implementation mirrors it).

**Interfaces:**
- Produces: `Task TryAddress(string address)` (normalises with `NormalizeServerAddress()`, throws `ArgumentException` for an invalid one; an address already saved behaves as `SetAddress`; otherwise it becomes the address in use without joining the list; fires `Changed`) and `Task ConfirmAddress()` (adds the trying address to the list, keeps it in use, fires `Changed`; no-op when nothing is trying). The trying address is held in memory only, so a new app start drops it. `SetAddress`, `ClearAddress`, `RemoveAddress`, `ReplaceAddress` and a second `TryAddress` end any trying address. `GetAddress` returns the trying address first; `GetAddressList` never includes it.

- [ ] **Step 1:** Write failing tests on the fake: `TryAddress_NewAddress_IsInUseButNotListed`; `TryAddress_SavedAddress_IsInUseWithNothingTrying` (then `ConfirmAddress` changes nothing); `ConfirmAddress_AfterTry_AddsToListAndKeepsInUse`; `ConfirmAddress_NothingTrying_DoesNothing`; `TryAddress_Invalid_Throws`; `SetAddress_AfterTry_DropsTrying`; `ClearAddress_AfterTry_NoAddressInUse`.
- [ ] **Step 2:** Add the two members to the interface with comments as the other members have; implement in the fake, then in `PreferencesServerAddressStorage` with a private `string? _trying` field and the same behaviour.
- [ ] **Step 3:** Run the new tests and the whole unit suite (other fakes of `IServerAddressStorage` must still compile): pass.

### Task 4: `SessionService` confirms the address

**Files:**
- Modify: `Presentation/Services/SessionService.cs` (new constructor parameter `IServerAddressStorage storageServerAddress`; check `PresentationRegistrationTest` and every `new SessionService(` in tests)
- Test: the existing `SessionService` test class (find with `grep -rl "SessionService(" Noxy.NET.Test`)

**Interfaces:**
- Consumes: `IServerAddressStorage.ConfirmAddress()` (task 3).

- [ ] **Step 1:** Write failing tests: `SignIn_Success_ConfirmsAddress`; `SignUp_Success_ConfirmsAddress`; `SignInWithGoogle_Success_ConfirmsAddress`; `SignIn_Fails_DoesNotConfirm`; `SignUp_Fails_DoesNotConfirm`; `SignInWithGoogle_Cancelled_DoesNotConfirm`; `Refresh_Success_DoesNotConfirm` (assert on a call counter added to the fake).
- [ ] **Step 2:** In `Apply`, call `await storageServerAddress.ConfirmAddress()` when `method is not null` (the three sign-in paths, not refresh), after the tokens are stored.
- [ ] **Step 3:** Run the session tests and `PresentationRegistrationTest`: pass.

### Task 5: `ServerAddressCheck`

**Files:**
- Create: `Presentation/Enums/ServerAddressStateEnum.cs` (`Invalid`, `Reachable`, `Unreachable`), `Presentation/Services/ServerAddressCheck.cs`
- Modify: `Presentation/ServiceCollectionExtensions.cs` (register scoped)
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/ServerAddressCheckTest.cs`

**Interfaces:**
- Consumes: `IAuthApiClient.Probe`, `StringExtensions.NormalizeServerAddress`.
- Produces: `ServerAddressCheck(IAuthApiClient)` with `Task<ServerAddressStateEnum?> Check(string? text, CancellationToken cancellationToken)`: `Invalid` for empty or non-address text without calling `Probe`; otherwise `Reachable` or `Unreachable` from `Probe(normalized, token)`; `null` when the token was cancelled (a superseded check).

- [ ] **Step 1:** Write failing tests: `Check_Empty_IsInvalidWithoutProbe`; `Check_NotAnAddress_IsInvalidWithoutProbe`; `Check_ProbeTrue_IsReachable`; `Check_ProbeFalse_IsUnreachable`; `Check_ProbesTheNormalisedAddress` (`"HTTPS://Host/"` becomes what `NormalizeServerAddress()` gives); `Check_TokenCancelled_ReturnsNull`.
- [ ] **Step 2:** Implement and register. Run the class: pass. `git add` the new files.

### Task 6: `ServerPicker` with the autosuggest

**Files:**
- Modify: `App/Components/Settings/ServerPicker.razor` and `.razor.css`, `App/Resources/AppTexts.resx` and `.Designer.cs`
- Read first: `Noxy.NET.UI.Shared/Components/InputElements/InputElementAutosuggest.razor` (how a free-typed value and `OnSearch` reach the owner; extend the shared component only if it cannot take free text, and say so)

**Interfaces:**
- Consumes: `IServerAddressStorage` (`GetAddress`, `GetAddressList`, `TryAddress`, `ClearAddress`, `SetAddress`, `Changed`), `ServerAddressCheck.Check`, `PresentationConstants.ServerCheckDelayMilliseconds`.
- Produces: unchanged public parameters of `ServerPicker` (`Disabled`), so `Login.razor` is untouched.

- [ ] **Step 1:** Replace the select with `InputGroupAutosuggest<string>` (options: the saved addresses; display: the address; debounce `ServerCheckDelayMilliseconds`; the cogwheel `Button` and `<ServerManageDialog>` stay). Keep the field text in the component. On a settled text: valid address, then `TryAddress`; invalid or empty, then `ClearAddress`. Then run `Check` with a fresh `CancellationTokenSource` (cancel and dispose the previous one first); a `null` result is ignored.
- [ ] **Step 2:** A status line under the field: while checking, the `ServerCheckChecking` text; then `ServerCheckReachable`, `ServerCheckUnreachable`, or the existing `ServerAddressInvalid` text. Same icons and wording style as the header's connection status (read `HeaderElement.razor`). Named properties for state to text and icon, no inline logic. Add the texts to `AppTexts` (both files). Invoke `blazor-scoped-css` before touching the CSS; no new variable.
- [ ] **Step 3:** Picking a suggestion or opening the dialog's list item sets the field text and the address in use (`SetAddress`) and refreshes the status. Follow `Changed` so the field shows the address chosen in the dialog.
- [ ] **Step 4:** Build the App (scratch folder, SDK 10): no errors. Hand check in the Windows app: type a saved address (suggestion appears, switches, status Reachable); type a new reachable one (status Reachable, sign in, restart: it is in the list); type a wrong one (Unreachable, sign-in buttons still enabled); clear the field (no address in use).

### Task 7: `ServerManageDialog` as a row list

**Files:**
- Modify: `App/Components/Dialogs/ServerManageDialog.razor` and `.razor.css`, `App/Resources/AppTexts.resx` and `.Designer.cs`
- Delete: `App/Components/Dialogs/ServerManageDialog.razor.js`
- Read first: `Organise/MetadataCheckList.razor(.css)` (row look), `Organise/MetadataItemList.razor` (⋮ button and `ContextMenu` use), `Scaffolding/RowMenuButton.razor`.

**Interfaces:**
- Consumes: `IServerAddressStorage` (`GetAddress`, `GetAddressList`, `SetAddress`, `ReplaceAddress`, `RemoveAddress`), `RowMenuButton`, `ContextMenu`, `ContextMenuItem.Item(..., isDestructive: true, icon: "delete", confirmText: AppTexts.ConfirmActionAgain)`.
- Produces: unchanged parameters (`Open`, `OpenChanged`, `OnChanged`).

- [ ] **Step 1:** Remove the `+` button, the add row, the JS module, the outside-click watcher and the custom two-step delete (fields `_isAdding`, `_confirming`, `_module`, `_watch`, `_reference` and their methods). Header is just the title.
- [ ] **Step 2:** Rows like `MetadataCheckList`: whole-row hover highlight, a leading `check` icon cell for the address in use (an empty cell of the same width otherwise), the address as `Ellipsis`, `RowMenuButton` in a trailing track (visible on hover and focus-within, always taking its space). Click on the row: `SetAddress`, `OnChanged`, close. Right click and the ⋮ open the `ContextMenu` with Edit (`AppTexts.CommonEdit`, icon `edit`) and Delete (`AppTexts.CommonDelete`, destructive, confirm). Edit turns the row into the input with cancel and save as today; saving an edit keeps the dialog open and raises `OnChanged`. Errors under the list as today.
- [ ] **Step 3:** Empty list shows the new `ServerDialogEmpty` text ("Type an address in the field and sign in."); delete the unused texts (`ServerDialogAdd`, `ServerDialogConfirmDelete`, and any other that no longer has a use; confirm each with a grep). Invoke `blazor-scoped-css` before the CSS.
- [ ] **Step 4:** Build the App and hand check: click a row switches and closes; right click and ⋮ open the menu; Delete needs the second click; Edit saves in place and the dialog stays; deleting the one in use clears the field; the dialog opens on an empty list.

### Task 8: Verify

- [ ] Run the whole unit suite and the integration tests touched in task 1; build the API and the App; report the output faithfully.
- [ ] Start the API and the Windows app: type the real server address, see Reachable, sign in, restart and find it saved; type a typo, see Unreachable.
- [ ] Add a "Built" section to the spec; delete this plan.
