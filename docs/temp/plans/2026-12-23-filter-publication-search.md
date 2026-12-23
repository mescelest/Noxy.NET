# Publication Search Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A signed-in Magpie user can find publications by name and kind, look inside one, subscribe or take their own copy, and get their own publication back into the library.

**Architecture:** One new server endpoint over the existing `Visible` rule; a second Fluxor feature for the search page beside `PublicationState`; the library changes (copy, restore) are pure domain functions called by `LibraryReducers`. The contents of a publication are shown with the existing `DiffList`.

**Tech Stack:** C# / .NET 11, ASP.NET Core, EF Core (SQLite), Blazor in MAUI (Windows), Fluxor, xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-16-publish-search-sync-sharing-design.md` ("Search", build step 2)

Paths below that start with `P.` are under `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.`; `UT/` and `IT/` are `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/` and `Noxy.NET.Test/Noxy.NET.Test.IntegrationTest/PoE2ItemFilter/`.

## Global Constraints

- Never commit. `git add` new files. No `rm` in repo commands.
- Pre-production: no compatibility code, no backfill.
- Search is shown only when signed in. Every request answers for the account of the token; a publication the caller may not see is as if it were not there.
- Others never see emails: results show the publisher name.
- One class per file (related Fluxor types may share). Razor: no ternaries or `&&` in markup; every `switch` lists every case; pages only compose components and have no CSS.
- CSS: invoke the `blazor-scoped-css` skill before writing any `*.razor.css`; ask before a new CSS variable; buttons set `Appearance` (Ghost or Outline).
- Follow `docs/UI-GUIDE.md`.
- Tests: `dotnet run --project <test project> -- -class "*Name"`. Build the app into a scratch folder with `-p:OutDir=...`.

## Builder's calls (to check)

- The spec says "reachable from the header"; Magpie has no header navigation, so the link is **Search** in the sidebar footer, above Library, shown when signed in.
- **Shared with me** and **Edit** wait for step 4 (nothing can be shared with one person yet). This step has **All** and **Mine**.
- **All** leaves out unpublished publications, your own too; **Mine** shows them.
- Page size 50, with a **Show more** button.
- The name is matched on the server after reading the rows (any letter case, any alphabet, no migration). Good for an invite-only server; a column and index would be needed with many thousands of publications.

## Review Focus

- An older search answering after a newer one: the newer result stays. (Task 2)
- Get it back while the item, or something below it, is in the trash: it comes back once, and leaves the trash. (Task 3)
- Add as my own copy of something already subscribed: a new copy is made, the subscription is untouched. (Task 3)
- A publication unpublished between the search and opening it: "This publication is not available.", no crash. (Task 2)
- Signing out on the Search page: results and the opened publication are cleared. (Task 2)

---

### Task 1: The server searches

**Files:**
- Create: `P.Application/Models/Publications/PublicationSearch.cs`, `PublicationSearchResult.cs`
- Modify: `P.Application/Interfaces/IPublicationStore.cs`, `P.ServerPersistence/ServerPublicationStore.cs`, `P.API/Controllers/PublicationController.cs`
- Test: `IT/PublicationEndpointTest.cs`

**Interfaces — produces:**
- `record PublicationSearch(string Text, LibraryItemKindEnum? Kind, bool IsMine, int Page)`
- `record PublicationSearchResult(IReadOnlyList<PublicationInfo> List, bool HasMore)`
- `Task<PublicationSearchResult> IPublicationStore.Search(Guid userID, PublicationSearch search, CancellationToken cancellationToken = default)`
- `GET publications?text=&kind=&mine=&page=`

- [ ] **Step 1: Failing tests** (make the second account as the class's other two-account tests do):
  - `Search_All_FindsOthersByPartOfTheName_WhateverTheCase`: "Ærlig Rares" is found by `text=ærlig`; the result carries the publisher name and `IsOwner == false`.
  - `Search_NewestFirst`: published A then B → `[B, A]`; publishing a new version of A → `[A, B]`.
  - `Search_Kind_KeepsOnlyThatKind`.
  - `Search_Unpublished_IsInMineOnly`: after `DELETE`, not in All for either account, in the owner's `mine=true` with `IsWithdrawn`, never in the other's.
  - `Search_Pages`: 51 publications → page 0 has 50 and `HasMore`, page 1 has 1 and not.
  - `Search_BadRequest_Is400`: `page=-1`, `kind=Link`, `kind=99`, text of 257 characters.
  - Add `GET /publications` to `Unauthenticated_Is401`.
- [ ] **Step 2:** Run `-class "*PublicationEndpointTest"`. Expected: the new tests fail.
- [ ] **Step 3:** Implement. Start from `Visible`; `IsMine` filters on `OwnerID`, otherwise drop `IsWithdrawn`; kind in the query; order by `TimePublished` descending, then `ID`; match `Text.Trim()` with `StringComparison.OrdinalIgnoreCase` in memory; then skip and take 51 to know `HasMore`. An empty text matches all.
- [ ] **Step 4:** Run the class. Expected: all pass.
- [ ] **Step 5:** `git add` the new files.

### Task 2: The app searches and opens

**Files:**
- Modify: `P.Application/Interfaces/IPublicationRemote.cs`, `P.Storage/ServerAccountClient.cs`, `UT/Fakes/FakePublicationRemote.cs`
- Create: `P.Presentation/Features/Publications/PublicationSearchState.cs`, `PublicationSearchActions.cs`, `PublicationSearchReducers.cs`, `PublicationSearchEffects.cs`
- Test: `UT/PublicationSearchTest.cs`

**Interfaces — consumes:** Task 1's records and endpoint.
**Produces:**
- `Task<PublicationSearchResult> IPublicationRemote.Search(PublicationSearch search)`
- `PublicationSearchState`: `PublicationSearch Search`, `ImmutableList<PublicationInfo> List`, `bool HasMore`, `bool IsSearching`, `int RequestNumber`, `OpenedPublication? Opened`, `Guid? OpeningID`, `string? Problem`
- `record OpenedPublication(PublicationInfo Info, PublishedPackage Package, string Hash)`
- Actions: `SearchAction(PublicationSearch Search)`, `SearchedAction(int Number, PublicationSearchResult Result)`, `SearchFailedAction(int Number, string Message)`, `OpenPublicationAction(Guid ID)`, `PublicationOpenedAction(OpenedPublication Opened)`, `OpenFailedAction(Guid ID, string Message)`, `ClosePublicationAction`

- [ ] **Step 1: Failing tests** (reducers called directly, effects as in `PublicationEffectsTest`):
  - `Searched_PageZeroReplaces_LaterPagesAppend`
  - `Searched_AnAnswerToAnEarlierSearch_IsDropped`: two `SearchAction`s, then `SearchedAction(1, …)` after `SearchedAction(2, …)` leaves the list of 2; same for `SearchFailedAction(1, …)`.
  - `Search_Unreachable_SaysWhy`
  - `Open_ReadsTheLatestPackage`
  - `Open_Unpublished_SaysItIsNotAvailable`: the remote throws `RemoteException`; `Problem` set, `Opened` null.
  - `Open_AnInvalidPackage_SaysSo`: message `PresentationTexts.TheServerSentAPackageThe`.
  - `Opened_AfterAnotherWasAskedFor_IsDropped`
  - `AnotherAccountOrSignedOut_ClearsEverything`, `SameAccountReadAgain_KeepsIt`
- [ ] **Step 2:** Run `-class "*PublicationSearchTest"`. Expected: compile errors.
- [ ] **Step 3:** Implement. `SearchAction` raises `RequestNumber`; the effect reads it from `IState<PublicationSearchState>` (reducers run first) and sends it back. Client: `GET /publications` with the query values escaped. The fake gets `SearchResult` and `SearchList` (what was asked).
- [ ] **Step 4:** Run the class, then `"*PublicationEffectsTest"`. Expected: PASS.
- [ ] **Step 5:** `git add`.

### Task 3: Contents, own copy, get it back

**Files:**
- Modify: `P.Domain/Services/LibraryDiff.cs`, `LibrarySubscription.cs`, `LibraryPublishing.cs`
- Modify: `P.Presentation/Features/Publications/PublicationSearch{State,Actions,Reducers,Effects}.cs`, `P.Presentation/Features/Libraries/LibraryReducers.cs`
- Test: `UT/LibraryDiffTest.cs`, `UT/LibraryCopyTest.cs`, `UT/LibraryRestoreTest.cs`, `UT/PublicationSearchTest.cs`

**Interfaces — consumes:** `OpenedPublication` (Task 2).
**Produces:**
- `IReadOnlyList<LibraryDiffEntry> LibraryDiff.Contents(LibraryExport export)`: every item as `Added`, with its lines (a block's rules, classes and base types; a group's blocks; a filter's groups; a color's hex).
- `ForkResult LibrarySubscription.AddCopy(Library library, PublishedPackage package)`
- `Library LibraryPublishing.WithRestored(Library library, PublishedPackage package, string hash)`
- `record RestorePreview(PublishedPackage Package, string Hash, IReadOnlyList<LibraryDiffEntry> EntryList)`, in `PublicationSearchState.Restore`
- Actions: `CopyPublicationAction(Guid ID)`, `CopiedAction(PublishedPackage Package)`, `GetBackAction(Guid ID)`, `RestorePreviewedAction(RestorePreview Preview)`, `AcceptRestoreAction`, `DismissRestoreAction`, `RestoredAction(PublishedPackage Package, string Hash)`

- [ ] **Step 1: Failing tests**
  - `Contents_ListsEveryItemWithWhatIsInIt` (filter, group, block with a colored rule, color; the rule line names the color).
  - `AddCopy_AllItemsGetNewIDs_AndPointAtEachOther_WithNoLink`; `AddCopy_OfASubscribedItem_LeavesTheSubscription` (`SubscribedSample`).
  - `Restore_IntoAnEmptyLibrary_AddsTheItemsWithAnOwnerLink`
  - `Restore_OverOwnItems_TakesThePublishedContent_AndKeepsWhatElseIsThere`
  - `Restore_WithAnExistingOwnerLink_UpdatesIt`
  - `Restore_WhatIsInTheTrash_ComesBackOnce_AndLeavesTheTrash`
  - `Restore_ASubscribedItemBelow_StaysWithItsSubscription`
  - Effects: `GetBack_NothingHere_RestoresAtOnce`, `GetBack_Differs_ShowsTheDifferenceFirst`, `GetBack_TheSame_JustLinks`, `GetBack_NotYours_SaysSo` (new text `ThisIsNotYourPublication`).
  - Reducers: `Copied_` and `Restored_` change the library the way the domain functions do.
- [ ] **Step 2:** Run `-class "*LibraryDiffTest" -class "*LibraryCopyTest" -class "*LibraryRestoreTest" -class "*PublicationSearchTest"`. Expected: compile errors.
- [ ] **Step 3:** Implement.
  - `Contents`: run each item's existing line function against the same item with its lists emptied.
  - `AddCopy`: read the package into `new Library()`, then write each item into `library` under a new ID, repointed; `WithCopy` takes a source and a target library, which `Fork` passes as the same one.
  - `WithRestored`: write every package item that is not read-only, drop the trash entries of those items, then `WithPublished`.
  - After a restore the effect also dispatches `PublicationCheckedAction([info.ID], [info])`, so the row shows its status.
- [ ] **Step 4:** Run the same classes plus `"*LibraryForkTest"` and `"*LibrarySubscriptionTest"`. Expected: PASS.
- [ ] **Step 5:** `git add`.

### Task 4: The Search page

**Files:**
- Create: `P.WindowsApp/Pages/Search.razor`; `P.WindowsApp/Components/Search/PublicationSearchView.razor`, `PublicationSearchRow.razor`, `PublicationView.razor`, `RestoreDialog.razor` (each with `.razor.css` if it needs one)
- Modify: `P.WindowsApp/Components/Layouts/FilterSidebar.razor`, `Components/Publications/DiffList.razor`, `_Imports.razor`, `Resources/AppTexts.resx` + `.Designer.cs`, `P.Presentation/Models/FilterLocation.cs`
- Test: `UT/FilterLocationTest.cs`

**Interfaces — consumes:** Task 2 and 3's state and actions; the existing `SubscribeAction`.
**Produces:** `FilterLocation.LinkToSearch(string relativePath)` (`"search"`, or `""` when on it, like `LinkToSettings`); `[Parameter] bool? IsContents` on `DiffList`, which hides the marks and the "Added" words.

- [ ] **Step 1:** Failing test `LinkToSearch_LeadsThere_AndBack` (`""`, `"search"`, `"search?view=mine"`); run `-class "*FilterLocationTest"`; implement; run again. Expected: FAIL, then PASS.
- [ ] **Step 2:** The view: a search box (300 ms delay), a kind choice (All kinds, Colors, Blocks, Groups, Filters), **All** and **Mine** (`search`, `search?view=mine`), rows of name, kind, publisher, version and date with `unpublished` where it is, **Show more**, and empty, searching and error states. It searches when opened and on every change. Signed out, it says to sign in (link to Settings) and asks nothing.
- [ ] **Step 3:** An opened publication replaces the list: **Back**, name and publisher, `DiffList IsContents`, and the buttons: someone else's, **Subscribe** and **Add as my own copy**; your own, **Get it back**. Already subscribed: **Subscribe** is disabled with "You have this already." `RestoreDialog` shows the difference with **Cancel** and **Get it back**. A toast says what was added.
- [ ] **Step 4:** Sidebar link `Search` (icon `search`), shown when `StateAccount.Value.IsSignedIn`.
- [ ] **Step 5:** Build the Magpie app into a scratch folder (0 errors), then the full unit suite and `IT` publication and library classes. Expected: all pass.
- [ ] **Step 6:** Add to the spec's "Built" section what step 2 built and the builder's calls above, and this hand check (with step 1's list, against a local server with two accounts, after `dotnet ef database update`): search finds the other account's filter; open, Subscribe, the row says "Subscribed"; publish a change, "update available"; Add as my own copy; delete your published filter and Get it back. `git add`.
