# Invites page

## Intent

The invite dialog (header button, a form above a list) did not work: it was cramped, jumped in height and gave no way to find an invite. Invites become a page of their own: a table of your invitations with the invite form in a column beside it, as the admin
pages are laid out.

## Goals

- A page at `/invites` with its own header and its own header button, replacing `InviteDialog`.
- A table of the caller's own invites with the columns Email, Status, Expires and a row menu (Copy, Revoke).
- Search by email in the page header.
- Sort by Email, Status and Expires.
- The invite form (email, "Expires after", Invite button) in the column beside the table, hidden with the side toggle.

## Non-goals

- No change to who may invite, to the registration modes, or to how codes are stored: the server keeps only the hash, and the app keeps the codes of the invites made in this run in memory (`IAdminService.InviteCodeOf`).
- No "Used by" column: an invite is bound to one email and only that email can sign up with it, so it would always equal the Email column. A used invite shows the status Used.
- No paging, no filter by status (search and sort only).
- `OrganiseLayout` and `OrganiseSideToggle` are reused as they are, not renamed.

## Anti-goals

- A second place to make invites. The dialog goes.
- Showing invites of other users.

## Constraints

- The page lists only the caller's own invites (the server already filters by caller).
- The header button keeps its rules: shown to holders of `ManageInvites`, and only while the registration mode is Invite only. It is pressed on the page, and a press there goes back to where the user was, like the admin button.
- App conventions: pages only compose components; no inline logic in markup; kebab-case classes; resource texts in `AppTexts`/`PresentationTexts`; no Async suffix without a sync twin.

## Approaches

1. **Reuse the table-plus-column layout of the organiser and admin pages** (picked). The same pieces, and the page looks and behaves like the admin panel.
2. Keep the dialog and restyle it. Rejected: it is the thing that did not work.
3. Make invites a section of the admin panel. Rejected: you want its own page and header button, and `ManageInvites` is not a panel right.

## Design

- **Route and rights.** `/invites`. The page is for holders of `ManageInvites` (and administrators); anyone else gets the not-found content, as on the admin page.
- **Layout.** `OrganiseLayout` with the table as the main content and the form as the side content. The header has the title, the search box in the centre (`PageHeader` `CenterContent`) and the side toggle at the end.
- **Table.** A grid like `AdminUsers`, with no resizable columns (the email takes what is left, the status and the time are as wide as their text). Email, Status and Expires have sortable headers; a click sorts ascending, a second click descending, a third
  goes back to the server's order (newest first). The sort and the search are in the page's own state and are not saved. Status sorts as Waiting, Used, Expired, Revoked. Expires shows the local date and time. Copy and Revoke are in a context menu, opened by a
  right-click on the row or by the menu button at its end, built like the row menu of `AdminUserRow`. A waiting invite has both entries; any other invite has no menu. Copy is disabled, with the reason on hover (`DisabledReason`), when this run of the app does
  not know the code (the server keeps only a hash, so an invite made before a restart cannot be copied). Revoke is a confirm entry: it asks to be pressed twice (`confirmText: AppTexts.ConfirmActionAgain`), like the other destructive entries. The status text is
  the muted grey, not green.
- **Search.** Filters the rows by email, case-insensitive, as you type. With no match the table is replaced by an empty state saying so.
- **Form column.** The email, "Expires after" and the Invite button, in a column. A new invite appears at once in the table (the list is read again after it is made).
- **Header button.** `HeaderRightsButtons` opens the page instead of the dialog.
- **Cleanup.** Delete `InviteDialog`, its texts that nothing uses any more, and the Copy and Revoke buttons of `InviteRow`; the row becomes a table row built like `AdminUserRow`.
- **Spec.** `2026-12-04-invite-only-registration-design.md` says invites live in a dialog and have no page; it is updated to point here.

## Left to the builder

- The names of the new components, the sort model (a plain class with behaviour, not a per-page wrapper) and the exact column widths.
- Whether the sort headers can reuse `SortHeaderCell` or need a small variant (it may be tied to the media table).
- Texts for the empty states and headers.

## Built

- **Model.** `InviteListQuery` (search + sort state with `Apply`, `WithSortClicked`, `IsAscending`/`IsDescending`) and `InviteSortEnum` in the Presentation project. `InviteListModel.ExpiresTextOf` gives the local time; the status text of a waiting invite is
  the plain word again. `DetailTextOf` and its text are gone. `InviteListQuery` does not return `SortDirectionEnum` because Presentation has no reference to the UI library; `InviteTable` maps it.
- **Page.** `Pages/Invites.razor` (`/invites`) composes `InviteLayout`, which gates on `Rights.CanInvite` (not found otherwise), re-reads the rights, reads the list (and again after a create or a revoke) and composes `OrganiseLayout` with `InviteTable` (header
  with search and side toggle, sortable grid) and `InviteForm` (the form beside it). `InviteRow` is a grid row with a context menu opened by right-click or `RowMenuButton`: Copy (disabled with `InvitesCopyUnavailable` as its reason when
  `IAdminService.InviteCodeOf` has no code) and Revoke (`confirmText`, the confirm press). Only a waiting invite has a menu.
- **Header.** `HeaderRightsButtons` navigates to `AppConstants.InvitesRoute`; the button is pressed on the page and goes back to where the user was.
- **Removed.** `InviteDialog`, the `InviteDialog*` texts (renamed to `Invites*` where kept) and the Copy and Revoke buttons of the old row.
- **Tests.** `InviteListQueryTest` and `InviteListModelTest`; the Razor and CSS are compile-checked only.
- **Checked by hand:** not yet (see the list in the plan).
