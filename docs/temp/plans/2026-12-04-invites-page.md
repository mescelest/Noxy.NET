# Invites Page Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the invite dialog with an Invites page (`/invites`): a table of the caller's invites with search and sort, a row context menu (Copy, Revoke), and the invite form in the column beside it.

**Architecture:** The page reuses `OrganiseLayout` (table as main content, form as side content) and `PageHeader` (search in the centre, `OrganiseSideToggle` at the end), as the admin pages do. Search and sort are a small immutable class in the Presentation project (`InviteListQuery`) that the table holds; the table is a plain CSS grid like `AdminUsers` (no resizable columns). Nothing changes on the server.

**Tech Stack:** .NET 10, Blazor Hybrid (MAUI), Fluxor, xunit v3. Razor/CSS cannot be tested; they are compile-checked and listed for a manual check at the end.

**Spec:** `docs/specs/mediaplayer/2026-12-04-invites-page-design.md`

## Global Constraints

- No commits are made by the agent; new files are `git add`ed (project rule). Plan steps say "stage", not "commit".
- Run unit tests with `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*<Name>"` (not `dotnet test`); no filter runs all (about 4300 tests).
- Compile-check the App with `dotnet build` into a scratch folder with SDK 10: a scratch dir holding `global.json` `{"sdk":{"version":"10.0.404","rollForward":"disable"}}`, run from there with the absolute csproj path, `-f net10.0-windows10.0.19041.0 -p:OutDir=<scratchpad>/appout/`. Do not add a `global.json` to the repo.
- The Bash tool has no Python; use sed or the Edit tool. Files use CRLF: anchor sed patterns without `$`.
- Conventions: one class per file; no inline logic in Razor markup (named methods or properties); lowercase kebab-case CSS classes (root type-name class excepted); pages only compose components; `[EditorRequired]` not `required` for parameters; reference-type parameters use a field with `[AllowNull]`, enums/bools/ints are nullable with a `*Current` property; no `Async` suffix without a sync twin; no new CSS variables without asking; components set no outer margin; no CSS/JS in pages.
- Texts live in `AppTexts` (App) and `PresentationTexts` (Presentation): each is a `.resx` entry plus a hand-kept `*.Designer.cs` property.
- Pre-production: no fallbacks or migration for removed texts or components.

## Review Focus

- Search with leading/trailing spaces, mixed case, or only spaces: should behave like an empty search or trim; never throw.
- A sort tie (same status, same email apart from case): the order stays that of the server list, and the third click on a header returns to the server order.
- After creating or revoking an invite the list is read again: the search and the sort stay as the user set them.
- An invite with nothing to offer (not waiting): its row has no menu button and a right-click on it opens nothing. A waiting invite always has the menu.
- Copy is enabled only when the app knows the code (`IAdminService.InviteCodeOf` not null) and otherwise disabled with its reason on hover; Revoke exists only while the invite is waiting and needs the confirm press.
- Sorting by Expires uses the time, not the text (the text is local and culture-bound).

---

## File Structure

- Create `Noxy.NET.MediaPlayer.Presentation/Enums/InviteSortEnum.cs`: `Email`, `Status`, `Expires`.
- Create `Noxy.NET.MediaPlayer.Presentation/Models/InviteListQuery.cs`: search + sort state with behaviour.
- Modify `Noxy.NET.MediaPlayer.Presentation/Models/InviteListModel.cs`: texts of a table row (status, expires); drop the detail line.
- Create `Noxy.NET.MediaPlayer.App/Pages/Invites.razor`: the route; composes `InviteLayout`.
- Create `Noxy.NET.MediaPlayer.App/Components/Invites/InviteLayout.razor` (+ `.css`): rights gate, load, refresh, composes `OrganiseLayout`, `InviteTable`, `InviteForm`.
- Create `Noxy.NET.MediaPlayer.App/Components/Invites/InviteTable.razor` (+ `.css`): header, search, sort headers, grid, empty states.
- Move and rewrite `Components/Admin/InviteRow.razor` (+ `.css`) to `Components/Invites/InviteRow.razor`: a table row with a context menu.
- Create `Noxy.NET.MediaPlayer.App/Components/Invites/InviteForm.razor` (+ `.css`): the form of the side column.
- Modify `Components/Layouts/HeaderRightsButtons.razor`: the button navigates to the page.
- Modify `AppConstants.cs`: `InvitesRoute`.
- Delete `Components/Dialogs/InviteDialog.razor` and `.css`.
- Modify `Resources/AppTexts.resx` + `AppTexts.Designer.cs`, `Presentation/Resources/PresentationTexts.resx` + `.Designer.cs`.
- Tests: `InviteListQueryTest.cs` (new), `InviteListModelTest.cs` (update), both under `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/`.
- Modify `docs/specs/mediaplayer/2026-12-04-invite-only-registration-design.md` and the new spec (Built section).

---

### Task 1: Row texts of the invite model

**Files:**
- Modify: `Noxy.NET.MediaPlayer.Presentation/Models/InviteListModel.cs`, `Presentation/Resources/PresentationTexts.resx` and `.Designer.cs`
- Test: `Noxy.NET.Test/.../Presentation/InviteListModelTest.cs`

**Interfaces:**
- Produces: `InviteListModel.StatusTextOf(ResponseInvite) -> string` (Waiting is the plain word again); `InviteListModel.ExpiresTextOf(ResponseInvite) -> string` (local date and time, `"g"`, `CultureInfo.CurrentCulture`). `DetailTextOf` and the text `InviteDetailUsedBy` are removed.

- [ ] **Step 1: Update the tests.** In `InviteListModelTest`: put the `Waiting` row back in `StatusText_PerStatus` (`nameof(PresentationTexts.InviteStatusWaiting)`); delete `StatusText_OfAWaitingInvite_SaysWhenItExpires` and the three `DetailText_*` tests; add `ExpiresText_IsTheLocalTimeInTheShortFormat` asserting `invite.TimeExpires.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)` equals `InviteListModel.ExpiresTextOf(invite)`.
- [ ] **Step 2: Run** `-class "*InviteListModelTest"`; expect a compile error for `ExpiresTextOf`.
- [ ] **Step 3: Implement** `ExpiresTextOf`; change the text `InviteStatusWaiting` back to `Waiting` (comment: "The status of an invite that has not been used and has not expired.") in the resx and the Designer summary; in `StatusTextOf` return the plain text for Waiting; delete `DetailTextOf`, the `InviteDetailUsedBy` resx entry and its Designer property.
- [ ] **Step 4: Run** `-class "*InviteListModelTest"`; expect all pass.
- [ ] **Step 5: Stage** the changed files.

### Task 2: Search and sort state

**Files:**
- Create: `Presentation/Enums/InviteSortEnum.cs`, `Presentation/Models/InviteListQuery.cs`
- Test: `Noxy.NET.Test/.../Presentation/InviteListQueryTest.cs`

**Interfaces:**
- Produces:
  - `enum InviteSortEnum { Email, Status, Expires }`.
  - `public sealed record InviteListQuery(string Search, InviteSortEnum? Sort, bool Descending)` with `public static InviteListQuery None { get; }` (empty search, no sort, ascending).
  - `InviteListQuery WithSearch(string? search)`.
  - `InviteListQuery WithSortClicked(InviteSortEnum sort)`: a different column sorts it ascending; the same column ascending becomes descending; the same column descending clears the sort.
  - `SortDirectionEnum DirectionOf(InviteSortEnum sort)`: `Ascending`/`Descending` for the active column, `None` otherwise (`Noxy.NET.UI.Enums`).
  - `List<ResponseInvite> Apply(IReadOnlyList<ResponseInvite> inviteList)`: filters by email containing the trimmed search (`StringComparison.OrdinalIgnoreCase`; an empty or whitespace search keeps all), then sorts. Email sorts by `StringComparer.OrdinalIgnoreCase`, Status by `(int)Status` (Waiting, Used, Expired, Revoked), Expires by `TimeExpires`. The sort is stable (ties keep the server order, e.g. `OrderBy`/`OrderByDescending`), and with no sort the server order is kept.

- [ ] **Step 1: Write the tests** (`InviteListQueryTest`), each with a small list built by a local `Invite(email, status, expires)` helper: `Apply_FiltersByEmailIgnoringCaseAndSurroundingSpaces` (`"  BOB "` finds `bob@x.com`), `Apply_AWhitespaceSearchKeepsEverything`, `Apply_WithNoSortKeepsTheServerOrder`, `Apply_SortsByEmailIgnoringCase`, `Apply_SortsByStatusInTheOrderWaitingUsedExpiredRevoked`, `Apply_SortsByTheTimeNotTheText` (two invites whose `TimeExpires` order differs from their `ExpiresTextOf` text order, e.g. 9 Dec and 10 Dec), `Apply_DescendingReverses`, `Apply_TiesKeepTheServerOrder` (two invites of the same status), `WithSortClicked_CyclesAscendingDescendingNone`, `WithSortClicked_ADifferentColumnStartsAscending`, `DirectionOf_IsNoneForColumnsThatAreNotSorted`, `WithSearch_NullBecomesEmpty`.
- [ ] **Step 2: Run** `-class "*InviteListQueryTest"`; expect compile failure.
- [ ] **Step 3: Implement** the enum and the record as specified above.
- [ ] **Step 4: Run** `-class "*InviteListQueryTest"`; expect all pass.
- [ ] **Step 5: Stage** the new files.

### Task 3: Texts and the route constant

**Files:**
- Modify: `App/AppConstants.cs`, `App/Resources/AppTexts.resx`, `AppTexts.Designer.cs`

**Interfaces:**
- Produces: `AppConstants.InvitesRoute = "invites"`. Texts (each with a comment in the resx): `InvitesTitle` ("Invites"), `InvitesSearch` ("Search by email"), `InvitesColumnEmail` ("Email"), `InvitesColumnStatus` ("Status"), `InvitesColumnExpires` ("Expires"), `InvitesNoMatchTitle` ("No invites match your search"), `InvitesFormTitle` ("New invite"), `InvitesCopyUnavailable` ("The code is only kept while the app that made the invite stays open, so this one cannot be copied any more."). The existing `InviteDialogLoading`, `InviteDialogEmpty`, `InviteDialogAdd`, `InviteDialogCopy`, `InviteDialogRevoke`, `InviteDialogCopied` are renamed to `InvitesLoading`, `InvitesEmpty`, `InvitesAdd`, `InvitesCopy`, `InvitesRevoke`, `InvitesCopied` (resx name, Designer property and every use); `InviteDialogTitle` is removed once `InviteDialog` is gone (Task 7).

- [ ] **Step 1: Add** the constant and the new texts (resx entry + Designer property each); rename the six texts everywhere they are used (grep for the old names).
- [ ] **Step 2: Build** the App (see Global Constraints); expect success.
- [ ] **Step 3: Stage.**

### Task 4: The row, the table and the form

**Files:**
- Create: `App/Components/Invites/InviteRow.razor` (+ `.css`) (moved from `Components/Admin/`; delete the old files), `InviteTable.razor` (+ `.css`), `InviteForm.razor` (+ `.css`)

**Interfaces:**
- Consumes: `InviteListQuery` (Task 2), `InviteListModel.StatusTextOf/ExpiresTextOf` (Task 1), `IAdminService.InviteCodeOf`, `RowMenuButton`, `ContextMenu`/`ContextMenuItem.Item(..., confirmText:)`, `TableHeaderCellSort`/`SortHeaderCell`, `PageHeader`, `OrganiseSideToggle`, `EmptyState`, `InputControlText` (Search type), the form markup of today's `InviteDialog`.
- Produces:
  - `InviteRow`: `[EditorRequired] ResponseInvite Invite`, `string? Code`, `EventCallback<string> OnCopy`, `EventCallback<Guid> OnRevoke`. A grid row (`role="row"`) with cells Email (`Ellipsis`), Status (muted grey, `--color-muted`, not green), Expires, and `RowMenuButton` + `ContextMenu` built like `AdminUserRow` (menu opened by right-click on the row and by the button). Items for a waiting invite: Copy (`icon: "content_copy"`; disabled with `disabledReason: AppTexts.InvitesCopyUnavailable` when `Code` is null) and Revoke (`isDestructive: true, icon: "block"`, `confirmText: AppTexts.ConfirmActionAgain`, the confirm press). Any other invite has no items: an empty `<span>` in place of the button and no context menu.
  - `InviteTable`: `[EditorRequired] List<ResponseInvite> InviteList`, `Func<Guid, string?> CodeOf` is NOT used; it takes `[EditorRequired] EventCallback<Guid> OnRevoke`, `EventCallback<string> OnCopy`, and injects `IAdminService` only to give each row `Code`. It holds `InviteListQuery _query`; header = `PageHeader` with the title, `CenterContent` the search box (as in `MetadataItemList`: `InputControlText class="search" Type=Search OnInputDelay="0"`), `EndContent` `OrganiseSideToggle`. The grid style is `grid-template-columns: {TableLayout.TrackTitle} auto auto {TableLayout.TrackMenu}`; the header cells Email, Status, Expires are sortable (`SortHeaderCell`, `Direction="_query.DirectionOf(...)"`, click calls `WithSortClicked`). Empty list: `EmptyState` with `InvitesEmpty` and the mail icon. Search with no match: `EmptyState` with `InvitesNoMatchTitle`.
  - `InviteForm`: `EventCallback OnCreated`. A `WebForm` (`FormModelInvite`) with the email, the expiry select and the Invite button, laid out in a column; loads `GetInviteOptions` itself, shows a `Loader` and a `MessageBox` for a failed load, a toast for a failed create (as `InviteDialog.Add` does today), clears the email after a success and raises `OnCreated`. Heading `InvitesFormTitle`.

- [ ] **Step 1: Write** the three components and their CSS; the `.add-row` grid of the dialog is not carried over (the form is one column). Keep all logic in named members; handlers `Task`-returning without an `Async` suffix.
- [ ] **Step 2: Build** the App; expect success.
- [ ] **Step 3: Stage** the new files and the deletion of the old row.

### Task 5: The layout and the page

**Files:**
- Create: `App/Components/Invites/InviteLayout.razor` (+ `.css`), `App/Pages/Invites.razor`

**Interfaces:**
- Consumes: Task 4 components; `FeatureRightsState` (`Rights.CanInvite`, `IsLoaded`), `IAdminService.GetInviteList/RevokeInvite`, `IClipboardService`, `IToastService`.
- Produces: `/invites` route.

- [ ] **Step 1: `InviteLayout`** (`BaseComponentElementFluxor`): while `!StateRights.Value.IsLoaded` shows a `Loader`; when loaded without `CanInvite` shows the not-found content of the admin page (`NotFoundTitle`, `NotFoundMessage`); otherwise loads `GetInviteList` (failure: a `MessageBox` with `exception.ToActionMessage()`) and shows `OrganiseLayout` with `InviteTable` as `ChildContent` and `InviteForm` as `SideContent`. `Refresh()` re-reads the list (used after create and revoke; a failed read leaves the old list and shows the message); `Revoke(Guid)` calls the service, toasts a failure, then refreshes; `Copy(string)` copies and toasts `InvitesCopied` / the `IOException` message as `InviteDialog.Copy` does today. Dispatch `ActionRightsLoad` in `OnInitialized` like the admin page so a right changed while the page was closed is respected.
- [ ] **Step 2: `Invites.razor`**: `@page "/invites"`, `BaseComponentPageFluxor`, `<div class="@CssClass @FullscreenPageClass"><InviteLayout/></div>`.
- [ ] **Step 3: Build** the App; expect success.
- [ ] **Step 4: Stage.**

### Task 6: The header button

**Files:**
- Modify: `App/Components/Layouts/HeaderRightsButtons.razor`

- [ ] **Step 1:** Remove `InviteDialog` and its state (`_inviteOpen`, `OpenInvite`, `HandleInviteOpenChanged`). Add `IsOnInvites` (route `AppConstants.InvitesRoute` or below), `data-pressed`/`aria-pressed` on the invite button as the admin button has, and a `ClickInviteHandler` that goes back (`_returnUrl ?? string.Empty`) when on the page and otherwise remembers `Navigation.Uri` and navigates to `InvitesRoute`. Share the single `_returnUrl` field with the admin handler only if a user cannot be on both (they cannot: the routes are different pages); otherwise use a separate field.
- [ ] **Step 2: Build** the App; expect success.
- [ ] **Step 3: Stage.**

### Task 7: Remove the dialog and finish

**Files:**
- Delete: `App/Components/Dialogs/InviteDialog.razor`, `InviteDialog.razor.css`
- Modify: resx/Designer (remove `InviteDialogTitle` and any other text now unused), the two spec files

- [ ] **Step 1:** Delete the dialog; grep for `InviteDialog` and for every text name of the removed dialog and remove the leftovers (resx + Designer).
- [ ] **Step 2:** Update `2026-12-04-invite-only-registration-design.md`: where it says invites live in a dialog / have no page, point to the invites page spec and fix the sentences (invite button opens the page; the invite list is of the caller's own invites; `ManageInvites` still gives no admin panel). Add a **Built** section to `2026-12-04-invites-page-design.md` describing the files and the manual-check result.
- [ ] **Step 3:** Run the whole unit test suite; expect 0 failures. Build the App; expect success.
- [ ] **Step 4: Manual check list for the user** (cannot be driven from the CLI): the button opens the page and is pressed there, a second press goes back; the table lists only own invites; typing in the search filters by email; each header sorts ascending, descending, then back to the server order; the right-click and the row button open the menu with Copy/Revoke as allowed; Revoke needs two presses; an invite made now has Copy, one from before a restart does not; the form creates an invite that appears in the table with the search and sort kept; the side toggle hides the form and the table takes the width; a user without `ManageInvites` who opens `/invites` sees not-found.
- [ ] **Step 5: Stage** everything new.
