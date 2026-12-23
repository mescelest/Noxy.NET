# Publish, search, offline merge and sharing

Date: 2026-12-16
Status: design, not built. Covers build steps 4 to 6 of `2026-12-15-library-and-server-design.md`, and replaces that spec's "Publishing", "dependency closure" and offline-edit parts where they differ.

## Intent

People on one invite-only Magpie server can publish their colors, blocks, groups and filters, find and use each other's, work on a filter together, and edit offline without losing work.

## Goals

- Publish a library item with everything it needs. Others subscribe (read-only, with updates they accept) or take their own copy.
- Search what has been published.
- Offline edits, and edits from a second device, are merged; a real clash is put to the user.
- Named editors can publish new versions of something you published.

## Non-goals

- Compiled output on the server.
- Live co-editing, or anyone writing another account's library.
- Moderation, ratings, tags, folders, search ranking.
- A user directory. New invite screens (the invite list in Settings stays as it is).

## Anti-goals

- Anything in your library changes without you accepting it (syncing your own devices excepted).
- Unsent work is lost or silently overwritten.
- A found filter changes under the person who subscribed to it.

## Constraints

- Pre-production: no compatibility code, no fallbacks for old shapes. The server database gets a new migration.
- The app works fully without an account. Everything here is shown only when signed in, except that subscribed items already in the library keep working offline and signed out.
- One account can never read or change another's library. Publications are the only things accounts share, and every publication request checks the caller's role.
- Follow `docs/UI-GUIDE.md` and the project's Razor/CSS rules.

## Approaches

**What the server stores for a publication**

1. **One self-contained package per version (picked).** A version is a `LibraryExport` snapshot: the item and everything below it. One audience, one diff, one accept. A found filter cannot change under anyone, and an editor's new block is just inside the package. Cost: two subscribed packages can carry different versions of one block.
2. Every item published by itself, a version pinning exact versions of each (the old spec). No duplicates, but one filter makes dozens of online items, each needing permissions worked out from what includes it, and an editor's new blocks would need an owner in the author's account.

**What an editor changes**

1. **The published version (picked).** The editor edits their own copy and publishes a new version; the author accepts it like any update.
2. The author's library directly. Rejected: two accounts would write one library, and a block used in the author's other filters would change there too.

**Who can find a publication:** chosen per publication, "Everyone on this server" or "People I pick" (picked over always-everyone and never-everyone).

## Publications

A **publication** is one published item: its own server-made ID, an owner, the kind and name, an audience, members, and numbered immutable versions. Each version has its package, author and time.

| Role       | See and subscribe | Publish a version | Audience, members, unpublish |
|------------|-------------------|-------------------|------------------------------|
| Owner      | yes               | yes               | yes                          |
| Editor     | yes               | yes               | no                           |
| Viewer     | yes               | no                | no                           |
| Anyone     | if "Everyone"     | no                | no                           |

- Members are added by typing their account's email. An unknown email says so. Viewers only matter when the audience is "People I pick".
- Others never see emails. Everyone picks a **publisher name** (unique on the server) the first time they publish; search and publications show that name. Member lists, shown only to the owner, show the email they typed.
- Editors can also publish copies of items they got from others; there is no "may republish" permission.
- **Unpublish** warns, then hides the publication from everyone but the owner. Versions are kept, not erased. Publishing again brings the same publication back, with the next number.
- A package holds no trash and no link records.
- A package has a size limit, set in the server's configuration (start at 4 MiB).

## Links: what the library remembers

`ItemOrigin` and `ItemPublishLink` are removed from the items. The library instead has a list of **links**, synced like any library item (a new kind):

`PublicationID`, `Role` (Owner, Editor, Subscriber), `Version` it is on, root kind and ID, the IDs of the items in that version, and a hash of its content.

- An item in no link, or in an Owner or Editor link, is **editable**.
- An item only in Subscriber links is **read-only**. This includes filters: their group switches cannot be changed. Fork first.
- A link has at most one root item, and an item has at most one Owner or Editor link as root.
- "Unpublished changes" = the hash of the item's closure now differs from the link's hash.

### Subscribing

The package's items go into the library under their own IDs, with a Subscriber link.

- An item you already own under the same ID is left as yours, and the dialog says which ones.
- An item held by two subscriptions takes its content from the version published last.

### Updates

The app asks the server for the latest version of every link at start and on "Sync now". A newer one shows **update available** on the root item, with a diff and Accept. Nothing changes before Accept.

- **Subscriber:** accepted items are overwritten, except items you own.
- **Owner or Editor:** the new version is merged with your copy (see Merging; base = the version your link is on). Conflicts are asked the same way.
- Items no longer in the package are removed only if no other link holds them, nothing of yours uses them, and you are a Subscriber. Otherwise they stay and become ordinary items. An Owner or Editor never has items removed from their library; they are only taken out of the group or filter.

A publication you can no longer see (unpublished, or removed from it) shows **original no longer available**. You keep your copy.

### Fork, remove, delete

- **Fork** (a subscribed root): the item and the subscribed items below it are copied under new IDs, your own uses are pointed at the copies, the link is dropped, and originals no other link holds are removed. No trace of the origin stays.
- **Add as my own copy** (from search): the same, on arrival.
- **Remove** (a subscribed root): drops the link and the items nothing else holds or uses. Items of yours that use one keep it, as an ordinary item. Nothing goes to the trash; it can be fetched again.
- A read-only item below a root cannot be deleted by itself.
- Deleting an item you published does not touch the publication. Its link stays, so restoring from the trash restores the state.

## Publishing

Publish (and Publish again) is on the item's row menu and editor page. The dialog shows the closure, the audience and, the first time, the publisher name. A closure with a missing item cannot be published and names it.

A publish carries the version it was based on. If the publication is newer, the server answers `409`: accept the update first, then publish.

## Search

A Search page, reachable from the header when signed in.

- Finds all four kinds, by part of the name, with a kind filter. Newest version first, paged.
- Only items published by themselves are listed. What is inside a package is seen by opening it.
- Views: **All** (everything you may see), **Shared with me**, **Mine** (including unpublished).
- Opening a result shows its contents read-only, with **Subscribe** and **Add as my own copy**.
- In **Mine**, **Get it back** brings your publication into the library with an Owner link (for an editor, under Shared with me: **Edit**, which gives an Editor link; a Subscriber link becomes an Editor link). Where the library still has the items, this is "revert to published" and shows the diff first.

## The diff

One component, used for updates, revert and conflicts. Items are listed as added, removed or changed. A changed block is shown rule by rule, a color as old and new swatch, a group or filter as its list of entries with adds, removes, moves and switches.

## Merging (offline and second device)

The device keeps `library.base.json`, the server's items at the revision its copy is based on. Unsent changes are the difference between base and copy; there is no separate queue of edits.

When the server has moved, merge item by item, over base, mine and theirs:

- Changed on one side only: that side.
- Changed the same way on both: no question.
- A group's blocks and a filter's groups merge by ID: adds and removes from both sides apply; the order comes from the side that reordered; both reordering differently is a conflict.
- Changed differently on both, or changed on one and deleted on the other: **conflict**.
- Deleted on one side while the other started using it (a block added to a group, a color set on a block): a **conflict** too. Keep it, or delete it and take it out of what uses it. (Decided 2026-12-23.)
- Merging another account's published version into your copy waits for step 4: until then nobody else can publish to your publications. (Decided 2026-12-23.)

With no conflicts, the result is saved and pushed without asking (a push refused again starts over). With conflicts, a banner opens a list; each has the diff and **Keep mine**, **Take theirs** or **Keep both** (mine saved as a copy under a new ID). Nothing is pushed until all are answered; editing goes on meanwhile.

While there are unsent changes the app retries every minute, besides at start, after a write and on "Sync now". The trash still stays on the device. This replaces "the server wins and the file is copied aside". The first sign-in choice is unchanged.

## Server

Tables beside the library's: publication, publication version (package JSON), publication member, publisher name. Endpoints, all signed in: publisher name; publish (first or next version); audience and members; unpublish; search; read a publication and one version; latest versions of a list of publications. A publication the caller may not see answers `404`. The server validates a package with the same codec rules as library items.

## Build order

One plan each, written after the one before it is built. Each ends with a check by hand against a local server with two accounts.

1. **Publish and subscribe:** links, publications for "Everyone", updates, diff, fork and remove.
2. **Search.** Plans 1 and 2 are checked by hand together, since subscribing needs a way to find something.
3. **Merging.**
4. **Sharing:** "People I pick", viewers, editors.

## Left to the builder

Component and type names, the exact layout of the Search page and dialogs, route names, page size, and how the hash is computed.

## Built

### Step 1: publish and subscribe (2026-12-16)

Built: library links (`LibraryLink`, a synced item kind that replaces `ItemOrigin` and `ItemPublishLink`), read-only subscribed items, subscribe, update with a diff, fork and remove, publishing with publisher names and a stale-version check, the server tables,
endpoints and migration (`ServerInitial`, one migration for the whole server database since 2026-12-23), the status labels, the publish and update dialogs.

Differs from the text above:

- What you already own is left out of a subscription's item list, so subscribing never makes your own item read-only.
- Publishing something that uses a subscribed item leaves that item out of the Owner link, so it stays read-only.
- A publication cannot change which item it is a publication of (`400`).
- Subscribing has no screen yet: it comes with Search (step 2), which is where a publication is found.

Checked by hand on 2026-12-23: the user reports the screens work. The list checked against:

1. Publish a filter; the dialog names what goes with it and asks for a publisher name the first time. The row and the overview say "Published".
2. Change a block of it: "Unpublished changes". Publish changes: "Published" again.
3. Unpublish (two presses): "Unpublished". Publish changes brings it back.
4. Also look at: the menus of rows and editor pages, the filter name field with its label and button, the color table columns, and that dragging still works.

### Step 2: search (2026-12-23)

Built: `GET /publications` (part of the name, kind, mine, pages of 50, newest first), the Search page with its opened publication, Subscribe, Add as my own copy, and Get it back with the difference shown first.

Differs from the text above, or settles what it left open:

- The link to Search is in the sidebar footer, shown when signed in: Magpie has no header navigation.
- Views are **All** and **Mine**. "Shared with me" and **Edit** (Editor links) wait for step 4.
- **All** leaves out unpublished publications, your own too; **Mine** shows them.
- The name is matched on the server after reading the rows (any letter case, any alphabet). With many thousands of publications this needs a column and an index.
- Get it back first restores what of it is in the trash, so your own groups and filters that used a deleted item use it again.
- There is no separate "revert to published" button elsewhere: it is Get it back.
- The difference Get it back shows also covers what is only in the trash, and your own lists that would get a deleted item back.

Checked by hand on 2026-12-23: the user reports the screens work. The list checked against:

1. Search finds the other account's filter; open it and see what is in it.
2. Subscribe: the filter is in the library, read-only, and says "Subscribed". The owner publishes a change: "update available".
3. Add as my own copy.
4. Delete your published filter, open it under Mine and Get it back. Change a block and Get it back again: the difference is shown first.

### Step 3: merging (2026-12-23)

Built: `library.base.json`, the item-by-item merge with entry merges for groups and filters, the question for an item deleted on one side and newly used on the other, the banner and dialog with Keep mine, Take theirs and Keep both, and the retry every minute.
No server change.

Differs from the text above, or settles what it left open:

- While a choice is waiting, nothing from the server reaches the device; everything is applied once all are answered.
- Publication links are never asked about: an unsubscribe or unpublish beats a change, else the later version counts.
- The account data no longer keeps a revision or an "unsent" mark: both follow from the base.
- A copy with no items and no trash is taken for a lost file, not for a deletion of everything.
- Changes from another device that a retry finds are merged behind the loading screen.
- Without a base (first sign-in, another account) the server's library is taken and a copy of the file is kept.
- A library file that cannot be read keeps editing closed, with Try again; it is never treated as empty.
- A lost or damaged file is brought back from the base, also while the server is down.
- The recovery offer is answered before the library is read, so a restored copy is merged like any other edit.
- Signing in again to the same account merges what was edited meanwhile.
- Two accepted versions of one subscription are not mixed: the later one is taken whole, and what your own items use stays.
- A server whose database was started over has no row for what the device saw there: the two libraries are put together, and nothing counts as deleted.
- Known and left: two devices that subscribe to one publication before syncing end up with two links to it.

Checked by hand on 2026-12-23: the user reports the screens work. The list checked against:

1. Sign in, stop the server, rename a block. Start the server: within a minute the change is there.
2. Stop the server, rename one block here; change another on a second device (or a second account folder); no question is asked and both changes are there.
3. Change the same block on both: the banner shows; try each of the three answers.
4. Add a block to a group here while the other side deletes it: the question names the group.

