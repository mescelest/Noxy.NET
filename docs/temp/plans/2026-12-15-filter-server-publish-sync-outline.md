# Item filter server: publish, search, sync, invites (outline)

This is **not** a task-by-task plan. It covers build steps 4 to 6 of `docs/specs/poe2itemfilter/2026-12-15-library-and-server-design.md`. Those steps depend on interfaces and decisions that only exist once the foundation plan is built, and on spec points that are still marked "Not decided". Turn each section below into a full plan, in the format of the
other plans, after the one before it is done and checked.

**Needs first:** `2026-12-15-filter-local-library.md`, `2026-12-15-filter-library-editors.md`, `2026-12-15-filter-server-foundation.md`.

## A. Publish and subscribe

What to build:
- `ItemPublishLink` and `ItemOrigin` (the models exist, unused, from the library plan) get their behaviour: publish an owned item, republish for a new immutable version, state against the online version (never published, up to date, unpublished changes).
- Server tables: online items (own ID per author's item, same as the local ID), immutable versions, the pinned closure of each group and filter version.
- Publish shows the closure first (`LibraryClosure`, library plan Task 7), then publishes each item as its own online item.
- Subscribe brings a closure in as subscribed items (read-only, with an origin). Fork drops the origin completely. Update prompts: the library shows "update available" with a diff, accepting changes every filter that uses it; a group's update includes its blocks; a block's update names colors that changed.
- Unpublish is explicit and warns about subscribers. Subscribers keep their copy ("original no longer available"). Fetching your own published item back after a local delete restores its publish link.

Open before planning: the spec's "Not decided" points on what the server keeps of unpublished versions, and the diff view for items (what a diff of a block looks like: rule by rule is the likely answer).

## B. Search

What to build:
- A search interface that is shown only when signed in: find filters, and (decision needed) blocks, groups and colors, by name; open a result to see its contents; "Add to my library" (subscribe) or "Add as my own copy" (fork on arrival).
- "My published items" as a view of the same search, which is also how an author fetches an item back.
- Loading a found filter pulls its pinned closure into the library and creates a local filter that points at it. The user compiles it themselves; the server never compiles.

Open before planning: what can be searched, ranking, tags or folders, and moderation. The spec lists these as not decided and non-goals for the first version; keep the first version to name search and newest first.

## C. Offline queue and merge

What to build:
- While signed in and offline, edits write to the local cache and go into a queue of item changes, each with the revision it was based on.
- On reconnect, push the queue. A stale base is a `409` from the server; merge at item level: items changed on only one side take that change; the same item changed on both is a conflict the user resolves (keep mine, take theirs; a group's block order is merged as a list by IDs, so an added block and a moved block can both survive).
- Deletes travel as the trash does: a deleted item is a change with `IsDeleted`.
- Published versions never conflict (immutable). Republishing from a device that is behind the online version is rejected the same way and uses the same merge.

Open before planning: how the conflict UI looks. Start with "keep mine / take theirs / keep both as a copy" per item.

## D. Invites and sharing

What to build, following `docs/specs/mediaplayer/2026-12-04-invites-page-design.md`:
- Sharing a filter, or later a library folder, with named users as viewer or editor; a viewer sees it in search and can subscribe; an editor can push changes to it (and goes through the same revision check).
- This is the only step that makes a shared item writable by more than one account, so it is the first place the "one user cannot touch another's items" rule from the foundation plan needs to be extended with an explicit role check.

Open before planning: whether sharing is per filter or per library item, and whether editors can unpublish. Recommended start: per filter, with the filter's closure shared as a unit.

## Order and what to check between them

A, then B (A makes B useful). C can be done after A or after B; it needs only the foundation plan, so it can also be done before A if offline use matters more than sharing. D is last.

After each: a check in the running app against a local server with two accounts, by hand, written down as the last task of that plan.
