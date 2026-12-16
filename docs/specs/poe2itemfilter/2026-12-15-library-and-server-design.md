# Library, and the filter server

Date: 2026-12-15
Status: build steps 1 and 2 are built (see "Built"); the server (step 3 on) is not. Several points are marked "Not decided".
Steps 4 to 6 are designed in `2026-12-16-publish-search-sync-sharing-design.md`, which wins where the two differ.

This takes Magpie from "a filter is one JSON document with everything inside it" to "colors, blocks and groups are permanent library items, and a filter is an ordered list of groups". The server is the second half: it stores that library and lets people
publish
and find each other's items. The first half is useful with no server at all, so it is built first.

## Why

Today a filter owns its groups, blocks and colors (`Filter.GroupList`, `Filter.CustomColorCollection`). The only way to reuse a block or group in another filter is to export it to a file and import it. Colors have the same problem (the settings design
already planned a "Library" and a "Filter specific" part for them). The author wants:

- Blocks and groups that are permanent, and easy to reuse when starting a new filter.
- Sharing offline by import/export, and online by a search interface when logged in.
- Hosted filters that others can find, load and compile themselves.

## Goals

- A library of colors, blocks and groups that belongs to the user, not to a filter.
- A filter is an ordered list of references to library groups.
- Items can be published, found and subscribed to, with update prompts.
- The app works fully without an account. Logging in switches where the library is kept.
- Offline edits can be pushed to the server later.

## Non-goals

- Compiled output on the server. A filter is found, loaded, and compiled on the user's PC, as today.
- Live co-editing. Invites and sharing work like the media player's, and are a later piece.
- Moderation, ratings, tags and the search ranking. The search interface is described only as far as the model needs.

## The model

### Library items

Three kinds, with one set of rules: **color**, **block**, **group**. The dependency chain is filter → group → block → color. Each already has a stable `ID` (`FilterEntity.ID`, a version 7 `Guid`), which carries over unchanged.

Every item is in exactly one of these states:

| State          | Has                                | Can be edited     | Gets updates               |
|----------------|------------------------------------|-------------------|----------------------------|
| **Owned**      | no origin                          | yes               | no                         |
| **Subscribed** | `Origin` (online item ID, version) | no, fork it first | yes, when the user accepts |

**Fork** turns a subscribed item into an owned one. The origin is dropped completely: no origin ID, no version, no author link. The result is an ordinary owned item. Forking cannot be undone; the original can be fetched again as a new item.

(An optional plain-text "based on X by Y" note may be kept for credit. It has no behaviour. Not needed for the first version.)

### Filters

A filter is a name plus an ordered list of group references. A reference holds the group's ID and only a small amount of per-filter state: enabled, and its place in the order. Anything more belongs on the group, not on the filter, so that this does not grow
back
into per-filter overrides.

Compile resolves the references (filter → groups → blocks → colors) and writes the `.filter` text as today. A missing item is a compile error that names it.

### Using an item from elsewhere

Getting a block, group or color from someone puts it into the library as a subscribed item. Adding it to a filter is then an ordinary use of a library item. To use it "without reference", the user forks it first (the add dialog offers "add as my own copy",
which
does the fork and the add together). Detaching later is the same fork.

### Updates

Updates arrive at the library item and nowhere else. When a newer version of a subscribed item exists, the library shows "update available" with a diff, and nothing changes until the user accepts. Accepting changes every filter that uses the item, which is the
point of a library, as it is with colors today. A color change is mentioned in the update of the blocks that use it.

A group is one versioned unit that includes its blocks, so one new version covers the group and its blocks. A block's update mentions colors it uses that changed.

### Usage

Every library item shows "used in N ..." with a question-mark icon that opens the list: a color shows its blocks, a block shows its groups, a group shows its filters. One component serves all three. The same list is shown in the delete confirmation.

### Deleting

Deleting a library item is always allowed. What happens to what uses it:

- A group is removed from the filters that use it.
- A block is removed from the groups that use it.
- A color is replaced by "no color" in the blocks that use it (the game's default). The confirmation says this, since it changes the compiled result.

Deleted items go to a **trash** with their references recorded, so restoring one brings the links back. The trash is emptied after a time (Not decided: how long). The trash is also how a delete is told to the server during sync.

## Publishing

Publishing creates an **online version** of an owned item. It works like a git remote:

| Git                     | Here                                               |
|-------------------------|----------------------------------------------------|
| local branch            | the library item                                   |
| remote branch           | the online version                                 |
| push                    | publish, or republish                              |
| clone / fetch           | bring it back into the library                     |
| delete the local branch | delete the library item (the online version stays) |

- An owned item can have a **publish link**: the online ID and the last published version. An item has an origin or a publish link, never both (forking drops the origin; publishing a fork makes a new online item).
- The author's item keeps the same ID locally and online. Bringing it back after a local delete is a fetch from "my published items" in the search interface, with the publish link restored.
- The item shows its state against the online version: never published, up to date, or unpublished changes. If the local copy still exists, fetching is "revert to published" and shows a diff.
- Published versions are immutable. Republishing makes a new version. Only the author can republish.
- Deleting the local item does not touch the online version. **Unpublishing** is a separate, explicit action with a warning that people may be subscribed.
- Subscribers keep their copy when the original is unpublished. It shows "original no longer available" and stops receiving updates.

### The dependency closure

Publishing, exporting and subscribing all need an item's dependencies: a group needs its blocks, a block its colors. One routine builds that set, in dependency order, and the three use it.

- **Publish:** shows the list first, then publishes every item in it as its own online item.
- **Export (offline):** writes the item and the closure to a file. Import adds them to the library, skipping items already there (same ID, or same origin), and creates the filter that points at them.
- **Subscribe:** brings the closure in as subscribed items.
- A published filter pins the exact version of every item in its closure, so a filter someone found does not change under them until they accept an update.

## Storage and sync

A storage interface sits behind the library and the filters, with a local and a server implementation.

- **Not logged in:** everything is local. Nothing reaches the server. This is the full app.
- **Logging in:** on first login the app offers to upload the local library. After that the server is the source of truth and the local copy is a cache that also serves offline reads.
- **Offline edits** go into a queue. Each push carries the revision it was based on. If the server has moved, the push is rejected and merged at the level of items (blocks and groups have stable IDs, and a group is an ordered list of them). Two people rarely
  change the same block, so most pushes merge. A real clash asks the user to keep theirs or take the server's. Most conflicts will be one person on two devices.
- Published versions never conflict, because they are immutable. Only the author's own drafts need the revision check.
- Republishing from a device that is behind the online version is rejected the same way, and uses the same machinery.

Import/export of files stays. It is the offline way to share; the search interface is the online way and is only shown when logged in.

## Migration

Existing filters hold groups, blocks and colors inline. On first start of the new version:

1. Each filter's colors, groups and blocks move into the library with their existing IDs.
2. The filter becomes an ordered list of group references.
3. Two filters that each had a color with the same value but different IDs give two library colors. That is accepted.
4. The recovery copy (`recovery.json`) is written in the new shape; an old-shape file is migrated on read.
5. Old exports (a filter file, a group file with `ColorList`, a block file) still import: they are read as before and turned into library items.

## Build order

1. **Local library.** Library items, filter as group references, the usage lists, delete with trash, migration, import/export on the new model. No server.
2. **Block, group and color editors** that work on library items outside any filter. This is the largest piece of UI.
3. **Server.** Accounts, storage of the library, revisions, the storage interface and the login switch.
4. **Publish and search.** Online versions, the dependency closure, subscribe and the update prompts.
5. **Offline queue and merge.**
6. **Invites and sharing** like the media player.

## Built

Steps 1 and 2 of the build order, in `Noxy.NET.PoE2ItemFilter` (Domain, Presentation, WindowsApp). Not checked by hand in the running app yet (see the end of this section).

**Step 1, local library.**

- `Library` (Domain) holds the colors, blocks, groups, filters and the trash; a filter is an ordered list of `FilterGroupRef` (group ID and enabled). `Library.UsedBy(kind, id)` is the usage list. Delete goes to the trash with its links (`TrashEntry`,
  `TrashLink`) and `Restore` puts them back.
- State is `LibraryState` (Fluxor, `Presentation/Features/Libraries`; the folder is not named `Library` because that namespace would hide the Domain type). Old files are migrated on read; the recovery copy is written in the new shape.
- `DuplicateGroup` is shallow (the copy shares the blocks); the old clone was deep.

**Step 2, editors.**

- Addresses: `/library/{tab}` (Colors, Blocks, Groups, Filters, Trash), `/library/groups/{id}`, `/library/blocks/{id}[?group={id}][&from=library]`. `FilterLocation` builds and reads them, and `Up()` is where a delete or remove leaves to. The old `/group/...`
  addresses redirect. The tabs are links, not the shared `TabSet`, which cannot start on a chosen tab.
- The overview is the filter editor: rename, an on/off toggle per group, new group, add group from the library. A group page has the same for blocks. `AddFromLibraryDialog` offers "Use" (the item itself) or "Add as my own copy" (a copy under new IDs with no
  origin; for a group, also a copy of each block).
- "Used in N" is `UsageHint` (`UsageText`) with a popover list (`UsageList`); every delete is `DeleteItemDialog` (`DeleteConsequenceText`) and goes to the trash, so there is no "click again" on a delete. Only Delete forever and Empty trash in the trash tab
  still ask that way.
- The trash tab lists the newest first and says before a restore what comes back (`TrashText`, `TrashRowInfo`). A restore also brings back what the item needs that is in the trash too (a block its colors, a group its blocks, a filter its groups;
  `Library.RestoreSetOf`), not the places that held it. `LibraryDefaults.TrashDays` is null (kept until emptied) and nothing reads it.

**Left over.**

- Not checked by hand: the whole flow in the running app (navigation and breadcrumbs, add from the library, the usage popover, the delete dialog, delete a color in use and restore it, the look of the new rows and dialogs).
- The overview still has the old `TrashPanel`; it restores with needs but does not say so. The Trash tab replaces it.
- The Custom Colors comment in the compiled file lists every library color, not only the filter's.

## Not decided

- How long the trash keeps an item.
- Whether the "based on" credit note is kept after a fork.
- What the server keeps of unpublished versions. A published filter that pins them needs them to stay loadable, so the lean is to hide them, not erase them. Takedowns are a separate policy.
- The search interface: what can be searched (filters only, or blocks, groups and colors too), and how results are shown.
- Whether library items have folders or tags.
- Per-filter state on a group reference beyond enabled and order.

### Server, step 3 (built 2026-12-15)

- Accounts, tokens and invites are shared with the media player: `Shared/Noxy.NET.Shared.Server` (+ `.Persistence`, `.Api`); wire types in `Noxy.NET.Shared/Accounts`. Roles, rights and user removal stay in the media player.
- The filter server (`PoE2ItemFilter.API` + `.ServerPersistence`) has its own accounts and database. Closed until the owner (`Registration:AdministratorEmailList`, `SetupKey`) signs up and opens it to invited people.
- A library is stored as one row per color, block, group and filter, with one revision per user. A push carries the revision it was based on; stale is `409` and writes nothing. `LibraryItemCodec` (Storage) is used by both sides.
- The trash stays on the device; a delete travels as a deleted item. List order is not stored: a library read from the server is in creation order.
- The app (`LibraryStoreSwitch`) keeps `library.json` as the copy. It remembers the revision the copy is based on: unsent edits are sent if the server has not moved, otherwise the server wins and the file is first copied to `library.before-sync*.json`. There
  is no queue and no merge (step 5).
- First sign-in: with items on the device it asks whether to add them to the server's library or use the server's only. Settings has the account section.
- Password sign-in only; no Google sign-in. No deploy script for the server yet.
- Run locally: set `Authentication:Secret` and `Registration` settings with user secrets, `dotnet ef database update --project ...ServerPersistence --startup-project ...API`, then run the API (`http://localhost:5183`).

**Left over.** Not checked by hand: the account section and the loading spinner in the running app. Server changes made elsewhere that leave no filter at all do not replace what is open (`LibraryReducers.ReduceLoaded`).

**Also left.** `DuplicateGroup` is shallow: the copy shares its blocks. A server library with no filters does not replace what is open, a reload reopens the first filter, and an invite code has no copy button.
