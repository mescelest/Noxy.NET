# Publish and subscribe Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A signed-in Magpie user can publish a color, block, group or filter to the server for everyone, and the app can subscribe to a publication, accept its updates with a diff, fork it, remove it and unpublish.

**Architecture:** A version of a publication is one `LibraryExport` snapshot stored as JSON on the server. The library gets a list of **links** (synced as a new library item kind) that says which items came from, or are published as, which publication; items only in subscriber links are read-only, enforced in one place. All library operations are pure functions in Domain; Presentation calls them from reducers and talks to the server from effects.

**Tech Stack:** .NET 11, MAUI Blazor Hybrid, Fluxor, ASP.NET Core, EF Core + SQLite, Mediator (accounts only), xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-16-publish-search-sync-sharing-design.md` (build order step 1). Read it first.

## Global Constraints

- All paths below are under `Noxy.NET.PoE2ItemFilter/`; `P` = `Noxy.NET.PoE2ItemFilter`. Unit tests are in `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/`, endpoint tests in `Noxy.NET.Test/Noxy.NET.Test.IntegrationTest/PoE2ItemFilter/`.
- Never commit. `git add` every new file. There are no commit steps.
- Pre-production: no compatibility code and no reading of old shapes.
- Run tests with `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"` (same for `...IntegrationTest`). `dotnet test` is refused.
- Build the app into a scratch folder: `dotnet build Noxy.NET.PoE2ItemFilter/P.WindowsApp -p:OutDir=<scratchpad>/appout/`.
- Server package size limit: 4194304 bytes. Publisher name: 1 to 50 characters after trimming, unique ignoring case. `POST /publications/latest`: at most 500 IDs.
- This plan publishes for **Everyone** only. No audience, members, viewers, editors, search or merge (plans 2 to 4). Do not add fields or endpoints for them.
- Code rules: one class per file (closely related records may share); every enum `switch` lists every case, impossible ones throw with the reason; no `Async` suffix without a sync twin; pages only compose components; no inline logic in markup; `EditorRequired` without `required`; kebab-case CSS classes using `var(--…)` only (ask the user before a new variable); buttons set `Appearance` (outlined, never page-wide); components set no outer margin; use the `blazor-scoped-css` skill before any `*.razor.css`.

## Review Focus

1. Subscribing to your own publication: nothing is added and no link is made; the message says it is yours.
2. Accept or Publish while the server is unreachable: the library is unchanged and the reason is shown.
3. An edit that reaches a read-only item by a side door (drag to reorder, hotkey, file import, duplicate-and-replace): the item does not change.
4. Publishing something with a missing reference: nothing is sent and the missing item is named.
5. An update whose package has no root of the link's ID (a hand-made server answer): the update is refused, nothing is removed.

---

### Task 1: Links replace Origin and PublishLink

**Files:**
- Create: `P.Domain/Enums/PublicationRoleEnum.cs`, `P.Domain/Models/LibraryLink.cs`, `P.Domain/Models/LibraryItemKey.cs`
- Delete: `P.Domain/Models/ItemOrigin.cs`, `P.Domain/Models/ItemPublishLink.cs`
- Modify: `LibraryItemKindEnum.cs`, `Library.cs`, `FilterColor.cs`, `FilterBlock.cs`, `LibraryGroup.cs`, `Filter.cs`, `P.Storage/LibraryItemCodec.cs`, `P.Presentation/Features/Libraries/LibraryReducers.cs`, `P.Presentation/Models/PickerItem.cs`, and every switch over `LibraryItemKindEnum` (grep for it)
- Test: `LibraryLinkTest.cs` (new), `LibraryItemCodecTest.cs`, `PickerItemTest.cs`

**Interfaces — Produces:**
```csharp
public enum PublicationRoleEnum { Owner, Editor, Subscriber }
public enum LibraryItemKindEnum { Color, Block, Group, Filter, Link }
public sealed record LibraryItemKey(LibraryItemKindEnum Kind, Guid ID);

public record LibraryLink : FilterEntity
{
    public Guid PublicationID { get; init; }
    public PublicationRoleEnum Role { get; init; }
    public int Version { get; init; }
    public DateTimeOffset VersionTime { get; init; }   // when that version was published
    public LibraryItemKindEnum RootKind { get; init; }
    public Guid RootID { get; init; }
    public IReadOnlyList<LibraryItemKey> ItemList { get; init; }  // the root and everything below it
    public string Hash { get; init; }                  // of the content of that version
}

// on Library
IReadOnlyList<LibraryLink> LinkList { get; init; }     // same immutable pattern as BlockList
Library WithLink(LibraryLink link);                    // add, or replace by ID
Library WithoutLink(Guid linkID);
LibraryLink? LinkOfRoot(LibraryItemKindEnum kind, Guid id);
bool IsReadOnly(LibraryItemKindEnum kind, Guid id);    // held by a link, and every link holding it is Subscriber
```
`PickerItem.IsSubscribed` = `library.IsReadOnly(kind, id)`.

- [ ] **Step 1: Write failing tests** in `LibraryLinkTest`:
  - `IsReadOnly_OnlyForItemsHeldBySubscriberLinksAlone`: a block in a Subscriber link → true; the same block also in an Owner link → false; a block in no link → false.
  - `LinkOfRoot_FindsByKindAndID_NotByItems`: the root → the link; a block below the root → null.
  - `WithLink_ReplacesByID`: two `WithLink` of one ID → one entry with the second's `Version`.
  - In `LibraryItemCodecTest`, `Links_RoundTripAsItems`: `FromItems(ToItems(library))` keeps a link with all properties; `IsValid` is true for its item and false for the same JSON under another ID.
  - Change `PickerItemTest` to mark subscribed by a link instead of `Origin`.
- [ ] **Step 2:** Run `-class "*LibraryLinkTest"`. Expected: build failure, `LibraryLink` not found.
- [ ] **Step 3: Implement.** Link items use `LibraryItemKindEnum.Link` in the codec. Every other switch over the kind gets an explicit `Link` arm that throws "A link is not an item the user works with." (`Contains`, `UsedBy`, `ClosureOf`, trash, texts, selectors, delete dialog). Remove all `Origin = null, PublishLink = null`.
- [ ] **Step 4:** Run the whole unit project. Expected: PASS.

### Task 2: Read-only items cannot be changed

**Files:**
- Create: `P.Domain/Services/LibraryGuard.cs`
- Modify: `Library.cs` (the `Without*` methods), `LibraryState.cs`, `LibraryReducers.cs`
- Test: `LibraryReadOnlyTest.cs` (new)

**Interfaces:**
- Consumes: `Library.IsReadOnly`.
- Produces: `static bool LibraryGuard.AllowsEdit(Library before, Library after)`: false when any item that is read-only in `before` is missing from `after` or is a different instance.

`LibraryState.WithLibrary` returns `this` when the guard refuses. All edit reducers already go through it (check the two that use `with { Library = ... }`). Delete reducers do **not** use the guard: instead `Library.WithoutColor/Block/Group/Filter` return `this` when the deleted item is read-only, so deleting an item of your own still takes it out of whatever uses it. Trash restore does not use the guard.

- [ ] **Step 1: Write failing tests** (subscribed filter → group → block → color, built with `WithLink`):
  - `EditReducers_LeaveReadOnlyItemsAlone` (theory over rename color, set color value, rename block, set block color, a `RuleReducers` rule change, rename group, move block in group, remove block from group, add block to group, rename filter, switch a group off, move a group): `Assert.Same(state, result)`.
  - `Delete_OfAReadOnlyItem_DoesNothing` for each kind.
  - `OwnFilter_CanUseASubscribedGroup`: `AddGroupToFilterAction` on an own filter adds it.
  - `Duplicate_OfASubscribedBlock_IsEditable`.
  - `ImportBlockExport_IntoASubscribedGroup_AddsNothingToTheGroup`.
- [ ] **Step 2:** Run `-class "*LibraryReadOnlyTest"`. Expected: FAIL (states differ).
- [ ] **Step 3: Implement.**
- [ ] **Step 4:** Run `-class "*Library*Test"`. Expected: PASS.

### Task 3: Subscribe and update

**Files:**
- Create: `P.Domain/Models/PublishedPackage.cs`, `P.Domain/Services/LibrarySubscription.cs`
- Test: `LibrarySubscriptionTest.cs`

**Interfaces — Produces:**
```csharp
public sealed record PublishedPackage(Guid PublicationID, int Version, DateTimeOffset TimePublished,
    LibraryItemKindEnum RootKind, Guid RootID, LibraryExport Export)
{
    public IReadOnlyList<LibraryItemKey> Keys { get; }  // everything in Export
    public bool HasRoot { get; }
}

public sealed record SubscribeResult(Library Library, IReadOnlyList<LibraryItemKey> KeptList);

public static class LibrarySubscription
{
    public static SubscribeResult Subscribe(Library library, PublishedPackage package, string hash);
    public static Library Update(Library library, Guid linkID, PublishedPackage package, string hash); // Subscriber links only
}
```
Rules (spec "Subscribing", "Updates"):
- `KeptList` = items already in the library that are not read-only: they stay as they are. They are still listed in the link's `ItemList`.
- Root already yours (in no link, or in an Owner/Editor link), `!package.HasRoot`, or a link for the publication exists: the library is returned as it was.
- An item also held by another Subscriber link with a later `VersionTime` keeps its content.
- `Update`: overwrite the read-only items; add new ones; remove items that left the package when no other link holds them and nothing of yours uses them (they become ordinary items otherwise); set `Version`, `VersionTime`, `ItemList`, `Hash`. A filter that the root or a kept item refers to stays valid: no dangling reference may result.

- [ ] **Step 1: Write failing tests:**
  - `Subscribe_AddsEverything_ReadOnly_WithALink`
  - `Subscribe_KeepsAnItemOfYoursWithTheSameID_AndListsIt`
  - `Subscribe_ToYourOwnRoot_ChangesNothing`
  - `Subscribe_Twice_ChangesNothing`
  - `Update_Overwrites_Adds_AndRemovesWhatNothingUses`
  - `Update_KeepsARemovedItemThatYourGroupUses_AsAnOrdinaryItem`
  - `Update_WithoutItsRoot_ChangesNothing`
  - `SharedBlock_TakesTheVersionPublishedLast` (subscribe the newer first, then the older: the block keeps the newer content; then the other order: the newer wins)
- [ ] **Step 2:** Run `-class "*LibrarySubscriptionTest"`. Expected: build failure.
- [ ] **Step 3: Implement.** These write the library with `with`/`With*`, never through `LibraryState.WithLibrary`.
- [ ] **Step 4:** Run again. Expected: PASS.

### Task 4: Fork and remove

**Files:**
- Modify: `P.Domain/Services/LibrarySubscription.cs`
- Test: `LibraryForkTest.cs`

**Interfaces — Produces:**
```csharp
public sealed record ForkResult(Library Library, Guid RootID);
public static ForkResult Fork(Library library, Guid linkID);
public static Library Remove(Library library, Guid linkID);
```
- `Fork`: every read-only item of the link is copied under a new ID (`Guid.CreateVersion7`, blocks' rules get new IDs too); references inside the copies (rule color, `BlockIDList`, `GroupRefList` with its enabled state) and in editable items outside point at the copies; the link is dropped; originals that no other link holds are removed; other links and their items are untouched.
- `Remove`: drops the link; removes its items that no other link holds and nothing editable outside uses (and what those need stays). Nothing goes to `TrashList`.

- [ ] **Step 1: Write failing tests:**
  - `Fork_CopiesUnderNewIDs_AndTheCopyIsEditable` (assert no old ID remains anywhere in the forked closure)
  - `Fork_PointsYourOwnFilterAtTheCopy_WithItsSwitch`
  - `Fork_LeavesAnItemAnotherSubscriptionHolds`
  - `Remove_DropsItems_AndAddsNothingToTheTrash`
  - `Remove_KeepsAColorYourBlockUses`
  - `ForkThenSubscribeAgain_GivesAFreshCopyBesideTheFork`
- [ ] **Step 2:** Run `-class "*LibraryForkTest"`. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4:** Run again. Expected: PASS.

### Task 5: Diff

**Files:**
- Create: `P.Domain/Services/LibraryDiff.cs`, `P.Domain/Models/LibraryDiffEntry.cs`
- Test: `LibraryDiffTest.cs`

**Interfaces — Produces:**
```csharp
public enum DiffChangeEnum { Added, Removed, Changed }        // Domain/Enums/DiffChangeEnum.cs
public sealed record LibraryDiffLine(DiffChangeEnum Change, string Text);
public sealed record LibraryDiffEntry(LibraryItemKey Key, string Name, DiffChangeEnum Change, IReadOnlyList<LibraryDiffLine> LineList);
public static IReadOnlyList<LibraryDiffEntry> LibraryDiff.Between(LibraryExport before, LibraryExport after);
```
Lines, for a `Changed` entry:
- Color: `"Name: Old → New"`, `"#RRGGBBAA → #RRGGBBAA"`.
- Block: name, show/hide, then one line per rule by `Keyword` (`ToFilterLine()`, with the color's name in place of its ID); base types and classes added or removed, one line each.
- Group: name; blocks added, removed, `"Moved: <block name>"`.
- Filter: name; groups added, removed, moved, `"<group name>: off"` / `": on"`.
Items equal in content give no entry. Entries are ordered filter, groups, blocks, colors.

- [ ] **Step 1: Write failing tests:** `SameContent_GivesNothing`, `ChangedRule_IsOneRemovedAndOneAddedLine` (font size 32 → 45 gives `Removed "SetFontSize 32"`, `Added "SetFontSize 45"`), `ColorRule_NamesTheColor`, `AddedAndRemovedItems_AreListed`, `GroupOrder_IsReportedAsMoved`, `FilterSwitch_IsReported`.
- [ ] **Step 2:** Run `-class "*LibraryDiffTest"`. Expected: build failure.
- [ ] **Step 3: Implement.** Rule order alone in a block is a `Changed` line `"Rules reordered"`.
- [ ] **Step 4:** Run again. Expected: PASS.

### Task 6: Package codec and the shared models

**Files:**
- Create: `P.Application/Interfaces/IPackageCodec.cs`, `P.Storage/PackageCodec.cs`, `P.Application/Models/Publications/{PublicationInfo,PublicationVersion,PublicationPublish,PublicationPublishResult,PublicationPublishStatusEnum}.cs`
- Test: `PackageCodecTest.cs`

**Interfaces — Produces:**
```csharp
public interface IPackageCodec
{
    string Write(LibraryExport export);
    LibraryExport? Read(string json);      // null when it is not a package
    string HashOf(LibraryExport export);   // SHA-256, hex
    bool IsValid(string json, LibraryItemKindEnum rootKind, Guid rootID);
}
public record PublicationInfo(Guid ID, LibraryItemKindEnum Kind, Guid RootID, string Name, string PublisherName,
    int LatestVersion, DateTimeOffset TimePublished, bool IsOwner, bool IsWithdrawn);
public record PublicationVersion(Guid PublicationID, int Number, DateTimeOffset TimePublished, string Json);
public record PublicationPublish(Guid? PublicationID, int BaseVersion, LibraryItemKindEnum Kind, Guid RootID, string Name, string Json);
public enum PublicationPublishStatusEnum { Published, Stale, NotFound, NoPublisherName, AlreadyPublished }
public record PublicationPublishResult(PublicationPublishStatusEnum Status, PublicationInfo? Publication);
```
`IsValid`: parses; `rootKind` is Color, Block, Group or Filter; the root is in the package; `LibraryClosure.Of(new Library().Merge(export), rootKind, rootID)` has no missing item and covers everything in the package; IDs are unique; there is no trash (a package has no place for links).

- [ ] **Step 1: Write failing tests:** `WriteThenRead_RoundTrips`, `Hash_IsTheSameForTheSameContent_AndDiffersAfterARename`, `IsValid_RefusesNonsense_AMissingBlock_AWrongRoot_AndAnUnrelatedExtraItem`.
- [ ] **Step 2:** Run `-class "*PackageCodecTest"`. Expected: build failure.
- [ ] **Step 3: Implement** with `StoreJson.Options(catalog)`; the hash is over the unindented JSON.
- [ ] **Step 4:** Run again. Expected: PASS.

### Task 7: Server store and endpoints

**Files:**
- Create: `P.Application/Interfaces/IPublicationStore.cs`; `P.ServerPersistence/Tables/{TablePublication,TablePublicationVersion,TablePublisher}.cs`; `P.ServerPersistence/ServerPublicationStore.cs`; a migration `ServerPublications`; `P.API/Controllers/{PublicationController,PublisherController}.cs`; `P.API/Models/RequestPublisherName.cs`
- Modify: `ServerDataContext.cs`, `ServerPersistenceServiceCollectionExtensions.cs`, `ConfigLibrary.cs` (`MaxPackageBytes = 4194304`), `appsettings.json`, `Program.cs` (register `IPackageCodec`)
- Test: `PublicationEndpointTest.cs` (new, pattern of `LibraryEndpointTest`)

**Interfaces:**
- Consumes: Task 6.
- Produces:
```csharp
public interface IPublicationStore
{
    Task<string?> GetPublisherName(Guid userID, CancellationToken ct = default);
    Task<bool> SetPublisherName(Guid userID, string name, CancellationToken ct = default);   // false: taken
    Task<PublicationPublishResult> Publish(Guid userID, PublicationPublish publish, CancellationToken ct = default);
    Task<PublicationInfo?> Read(Guid userID, Guid id, CancellationToken ct = default);
    Task<PublicationVersion?> ReadVersion(Guid userID, Guid id, int number, CancellationToken ct = default);
    Task<IReadOnlyList<PublicationInfo>> ReadList(Guid userID, IReadOnlyList<Guid> idList, CancellationToken ct = default);
    Task<bool> Unpublish(Guid userID, Guid id, CancellationToken ct = default);             // false: not the owner's
}
```
| Route (all `[Authorize]`, user from the token) | Answers |
|---|---|
| `GET /publisher` | 200 `{ "name": string or null }` |
| `PUT /publisher` | 204; 400 bad length; 409 taken |
| `POST /publications` body `PublicationPublish` | 200 `PublicationInfo`; 400 invalid package or no publisher name; 404; 409 stale or already published; 413 too big |
| `GET /publications/{id:guid}` | 200; 404 |
| `GET /publications/{id:guid}/versions/{number:int}` | 200 `PublicationVersion`; 404 |
| `POST /publications/latest` body `Guid[]` | 200 list of the visible ones; 400 over 500 |
| `DELETE /publications/{id:guid}` | 204; 404 |

Rules: visible = not withdrawn, or the caller owns it. Versions of a withdrawn publication are kept and hidden with it. `PublicationID` null creates (version 1, `BaseVersion` ignored) unless the owner has one with the same kind and `RootID` → `AlreadyPublished`. Otherwise only the owner; `BaseVersion != LatestVersion` → `Stale`; publishing a withdrawn one brings it back. Two publishes from one base: exactly one succeeds (conditional `ExecuteUpdateAsync` inside a transaction, as `ServerLibraryStore.TryAdvance` does). Kind and `RootID` of a publication never change (else 400).

- [ ] **Step 1: Write failing tests:** `Unauthenticated_Is401` (every route), `Publish_WithoutAPublisherName_Is400`, `PublisherName_IsUniqueIgnoringCase`, `Publish_ThenAnotherUserReadsIt_WithThePublisherNameAndNoEmail` (assert the response body does not contain the email), `Republish_StaleBase_Is409`, `Republish_ByAnotherUser_Is404`, `Unpublish_HidesItFromOthers_NotFromTheOwner_AndRepublishBringsItBack`, `Publish_Invalid_Is400_TooBig_Is413`, `Latest_ReturnsOnlyWhatTheCallerMaySee`.
- [ ] **Step 2:** Run `-class "*PublicationEndpointTest"`. Expected: build failure.
- [ ] **Step 3: Implement.** Migration: `dotnet ef migrations add ServerPublications --project Noxy.NET.PoE2ItemFilter/P.ServerPersistence --startup-project Noxy.NET.PoE2ItemFilter/P.API`. `git add` it.
- [ ] **Step 4:** Run `-class "*PublicationEndpointTest"` and `-class "*LibraryEndpointTest"`. Expected: PASS.

### Task 8: Client

**Files:**
- Create: `P.Application/Interfaces/IPublicationRemote.cs`
- Modify: `P.Storage/ServerAccountClient.cs` (implements it, in a `Publications` region), `P.WindowsApp/MauiProgram.cs` (register `IPublicationRemote` and `IPackageCodec`)
- Test: `ClientSyncTest.cs` (integration, real client against the test server)

**Interfaces — Produces** (all throw `RemoteException` with the server's title):
```csharp
public interface IPublicationRemote
{
    Task<string?> GetPublisherName();
    Task SetPublisherName(string name);
    Task<PublicationInfo> Publish(PublicationPublish publish);
    Task<PublicationInfo> ReadPublication(Guid id);
    Task<PublicationVersion> ReadVersion(Guid id, int number);
    Task<IReadOnlyList<PublicationInfo>> ReadPublicationList(IReadOnlyList<Guid> idList);
    Task Unpublish(Guid id);
}
```
The controllers' problem titles are the user's messages: "This was published from another device. Sync and try again.", "You have already published this.", "That publisher name is taken.", "This publication is not available."

- [ ] **Step 1: Write failing test** `Publish_ReadByAnotherClient_AndAStaleRepublishSaysWhy`.
- [ ] **Step 2:** Run `-class "*ClientSyncTest"`. Expected: build failure.
- [ ] **Step 3: Implement.** `ReadPublicationList` sends in chunks of 500.
- [ ] **Step 4:** Run again. Expected: PASS.

### Task 9: State, actions and effects

**Files:**
- Create: `P.Presentation/Features/Publications/{PublicationState,PublicationActions,PublicationReducers,PublicationEffects}.cs`, `P.Presentation/Models/{LinkStatus,LinkStatusEnum}.cs`, `P.Domain/Services/LibraryPublishing.cs`, `Fakes/FakePublicationRemote.cs`
- Modify: `LibraryReducers.cs` (reducers for the library-changing actions)
- Test: `PublicationEffectsTest.cs`, `LinkStatusTest.cs`, `PublicationReducersTest.cs`

**Interfaces — Produces:**
```csharp
// Domain: the Owner link for what was just published
public static Library LibraryPublishing.WithPublished(Library library, PublishedPackage package, string hash);

[FeatureState] record PublicationState {
    ImmutableDictionary<Guid, PublicationInfo> InfoByID;   // by publication ID
    ImmutableHashSet<Guid> CheckedIDSet;                   // asked for; checked and not in InfoByID = unavailable
    bool IsBusy; string? Problem; string? PublisherName;
    UpdatePreview? Preview;   // record UpdatePreview(Guid LinkID, PublishedPackage Package, IReadOnlyList<LibraryDiffEntry> EntryList)
}

// Actions
PublicationCheckAction; PublicationCheckedAction(IReadOnlyList<Guid> AskedIDList, IReadOnlyList<PublicationInfo> List);
PublishDialogAction();                       // loads the publisher name
PublisherNameLoadedAction(string? Name);
PublishAction(LibraryItemKindEnum Kind, Guid ID, string? NewPublisherName);
PublishedAction(PublicationInfo Info, LibraryExport Export, string Hash);
SubscribeAction(Guid PublicationID);  SubscribedAction(PublishedPackage Package, string Hash);
UpdatePreviewAction(Guid LinkID);     UpdatePreviewedAction(UpdatePreview Preview);  UpdateDismissAction;
UpdateAcceptAction;                   UpdateAcceptedAction(Guid LinkID, PublishedPackage Package, string Hash);
ForkAction(Guid LinkID);  RemoveSubscriptionAction(Guid LinkID);
UnpublishAction(Guid PublicationID);  UnpublishedAction(Guid PublicationID);
PublicationFailedAction(string Message);

public enum LinkStatusEnum { None, Published, UnpublishedChanges, Unpublished, Subscribed, UpdateAvailable, Unavailable }
public sealed record LinkStatus(LinkStatusEnum Status, LibraryLink? Link)
{
    public static LinkStatus Of(Library library, LibraryItemKindEnum kind, Guid id, PublicationState publications, IPackageCodec codec);
}
```
Behaviour:
- A check runs on `LibraryLoadedAction` and `AccountLoadedAction` when signed in; it asks for every link's publication ID. A failed check leaves `CheckedIDSet` as it was (nothing turns "unavailable" because the server is down).
- Publish: closure with missing items → `PublicationFailedAction` naming each ("The block \"X\" is used here and is no longer in the library."), nothing sent. `BaseVersion` = the Owner link's version, `PublicationID` from it. The publisher name is set first when given. `Name` = the root's name.
- Status for an Owner link: withdrawn → `Unpublished`; closure hash ≠ link hash → `UnpublishedChanges`; else `Published`. Subscriber: unavailable or withdrawn → `Unavailable`; `LatestVersion > Version` → `UpdateAvailable`; else `Subscribed`. Signed out: from the link alone.
- Subscribe and accept read the version, check `IsValid`, then dispatch. Subscribing to your own → `PublicationFailedAction("This is your own publication.")`. Kept items are reported by toast, naming them.
- Fork, remove, publish and subscribe change `LibraryState` (not through the guard). A removed or forked open filter leaves another filter open.

- [ ] **Step 1: Write failing tests:**
  - Effects: `Publish_SendsTheClosure_AndAddsAnOwnerLink`, `Publish_WithAMissingBlock_SendsNothing_AndNamesIt`, `Publish_Unreachable_LeavesTheLibrary_AndSaysWhy`, `Accept_Unreachable_LeavesTheLibrary`, `Subscribe_ToYourOwn_SaysSo`, `Check_Failed_MarksNothingUnavailable`.
  - `LinkStatusTest`: one test per `LinkStatusEnum` value.
  - Reducers: `Subscribed_AddsTheItems`, `RemoveSubscription_OfTheOpenFilter_OpensAnother`, `Fork_OfTheOpenFilter_OpensTheCopy`.
- [ ] **Step 2:** Run `-class "*Publication*Test"`. Expected: build failure.
- [ ] **Step 3: Implement**, with `RunSafe` as in `AccountEffects`.
- [ ] **Step 4:** Run the whole unit project (`PresentationRegistrationTest` too). Expected: PASS.

### Task 10: Screens

**Files:**
- Create in `P.WindowsApp/Components/Publications/`: `PublishDialog.razor`, `UpdateDialog.razor`, `DiffList.razor`, `LinkStatusLabel.razor`, `ReadOnlyGate.razor` (+ `.razor.css` where needed)
- Modify: `LibraryRow.razor`, the four `Library*Row.razor`, `GroupPage.razor`, `BlockPage.razor`, `GroupOverview.razor`, `RightSidebar.razor`/`ColorEditor.razor`, `FilterNameField.razor`, `_Imports.razor`

**Behaviour** (texts exact):
- Row menu, signed in: "Publish…" (never published), "Publish changes…" (`UnpublishedChanges`, `Unpublished`), "Unpublish" (confirm press; "People who subscribed keep their copy and get no more updates.").
- Row and editor page, subscriber: the menu has "Show update" (`UpdateAvailable`), "Fork", "Remove"; no Rename or Delete.
- `LinkStatusLabel`: "Published", "Unpublished changes", "Unpublished", "Subscribed", "Update available", "Original no longer available"; nothing for `None`.
- `PublishDialog`: the closure's names by kind, "Everyone on this server can find and use it.", a "Publisher name" field only when none is set, Publish and Cancel. Shows `Problem`.
- `UpdateDialog`: `DiffList` of the preview, Accept and Cancel. An empty diff says "Nothing you can see has changed."
- `ReadOnlyGate`: wraps editor content in `<fieldset disabled>` with "Subscribed. Fork it to change it." and a Fork button above it. Drag handles of read-only lists are not draggable. Colors of subscriptions are disabled in the color editor.
- Use `Dialog`, `Button`, `ContextMenu` and the inputs the app already has (see `DeleteItemDialog`, `LibraryRenameDialog`).

- [ ] **Step 1: Implement** the components.
- [ ] **Step 2: Build** into the scratch folder. Expected: 0 errors.
- [ ] **Step 3:** Run `-class "*StyleRuleTest"`. Expected: PASS.

### Task 11: Verify and record

- [ ] **Step 1:** Run both test projects in full. Expected: PASS (rerun a single integration class that fails once; see the repo's known flakiness).
- [ ] **Step 2:** Add a "Built" section to the spec for step 1: what was built, where it differs, what was not checked by hand. The hand check runs with plan 2 (spec, "Build order"); write its publish part there now: publish a filter, change it, publish changes, unpublish, and check the status labels.
- [ ] **Step 3:** Tell the user that the server database needs `dotnet ef database update` before running.
