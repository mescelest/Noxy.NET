# Item filter library editors Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Colors, blocks and groups can be browsed, created, edited, duplicated and deleted outside any filter. A filter is built by adding groups from the library. Usage lists, delete confirmation and the trash are in the UI. This is build step 2 of the spec.

**Architecture:** A Library area in the Windows app with three lists (colors, blocks, groups) and the filters list. The existing block and group editors move from "inside a filter" routes to library routes and edit by ID. One shared "used in N" component with a question-mark popover serves all three levels.

**Tech Stack:** .NET 11, Fluxor 6.11.0, MAUI Blazor (Windows), the shared UI library (`Noxy.NET.Shared.UI`), xunit v3 for the logic.

**Spec:** `docs/specs/poe2itemfilter/2026-12-15-library-and-server-design.md`
**Depends on:** `docs/temp/plans/2026-12-15-filter-local-library.md` (all tasks done, so `LibraryState`, `Library.UsedBy` and the trash exist).

## Global Constraints

- Read `docs/UI-GUIDE.md` and `docs/specs/poe2itemfilter/2026-12-09-desktop-ui-design.md` before Task 1, and use the `blazor-scoped-css` skill before writing any `.razor.css` or a class on a component tag.
- Routed pages carry no CSS or JS. They are hubs: they put reusable components on the page, and the components carry the styling. `Pages/Group.razor` and `Components/Groups/GroupPage.razor` show the split; the library page follows it.
- No ternaries, `&&` or argument lambdas in Razor markup: they become properties and handler methods in the component.
- Use shared library components (`Noxy.NET.Shared.UI`) before writing a custom one. Add to the shared library only what is not Magpie-specific.
- Parameters are `[EditorRequired]`, not `required`. Switches list every case.
- Never commit. End each task with `git add` of the files it touched, by name. The working tree holds unrelated uncommitted work: leave it alone.
- Do not reword what the app says to the user in a way that changes meaning; keep the app's tone (short, plain sentences).
- Unit tests and the app build as in the library plan. UI tasks end with a check in the running app, since a build only proves the markup compiles.

## Review Focus

- Deleting an item that is in use: the confirmation says exactly what changes and where (a color says blocks lose it). (Task 5)
- A group edited from the filter's own group list, and from the library: one editor, one state. (Task 2)
- "Used in N" counts update when something else is deleted. (Task 4)
- The trash shows what a restore brings back before the user restores. (Task 6)

---

### Task 1: Library navigation and the lists

**Files:**
- Create: `WindowsApp/Pages/Library.razor`, `WindowsApp/Components/Library/{LibraryTabs,LibraryColorList,LibraryBlockList,LibraryGroupList,LibraryFilterList}.razor` (+ `.razor.css` where needed)
- Modify: `WindowsApp/Components/Layouts/FilterSidebar.razor` (the entry), `Routes.razor` if routes are listed there

**Interfaces:**
- Consumes: `LibraryState`, selectors from the library plan.

- [ ] **Step 1:** `Library.razor` at `/library` with `LibraryTabs` (Colors, Blocks, Groups, Filters, Trash). Each list is a component that selects only what it shows (`IStateSelection`), with a name filter at the top, "New" in the header, and a ⋮ menu per row (Rename, Duplicate, Delete). Rows show the "used in N" component from Task 4 once it exists; until then leave the slot out and add it in Task 4.
- [ ] **Step 2:** The color list shows a swatch, name and type (text, border, background). Reuse `ColorEditor` and `ColorTable` for editing; they now edit library colors by ID.
- [ ] **Step 3:** Build and check in the app: each tab lists the items of an imported old filter; New, Rename and Duplicate work; nothing else in the app changed. `git add`.

---

### Task 2: Block and group editors on library items

**Files:**
- Modify: `WindowsApp/Pages/Block.razor`, `Pages/Group.razor`, `Components/Groups/{BlockPage,GroupPage,GroupBlockList,BlockRow,GroupRow,GroupCard,GroupOverview,BlockContextMenu,GroupContextMenu,GroupSelectionMenu}.razor`, `Components/Inspector/*`
- Modify: routes

**Interfaces:**
- Produces: routes `/library/blocks/{BlockId:guid}` and `/library/groups/{GroupId:guid}`. The old `/group/{...}/block/{...}` routes redirect to them, so links in the app and any saved window state keep working. (Check how `FilterLocation` in Presentation/Models builds locations and update it, not each link.)

- [ ] **Step 1:** The group page edits a group's name and its ordered block list: add a block from the library (a picker with the block list and a search box), create a new block into the group, remove a block from the group (the block stays in the library), move a block. The block page is the block editor as it is, addressed by block ID alone.
- [ ] **Step 2:** The filter's own screen (what `GroupOverview` shows today) becomes the filter editor: the filter's name, its ordered group references with the enabled toggle, "Add group from library" and "New group". Drag to move stays.
- [ ] **Step 3:** Breadcrumbs say where you came from: the filter, or the library. If the page was opened from a filter, "back" returns to it.
- [ ] **Step 4:** Build, check in the app: edit a block from the library and from inside a group, and see one result. `git add`.

---

### Task 3: Add from the library

**Files:**
- Create: `WindowsApp/Components/Library/{LibraryPicker,AddFromLibraryDialog}.razor`

- [ ] **Step 1:** `LibraryPicker` is the one searchable list used for adding a group to a filter and a block to a group. A subscribed item (once there are any) is marked with an icon; no behaviour yet.
- [ ] **Step 2:** `AddFromLibraryDialog` offers "Use" and "Add as my own copy". "Use" adds the reference. "Add as my own copy" duplicates the item (new ID, no origin) and adds that. For a group, the copy is the group and a copy of each of its blocks, since "my own" should not move when the original's blocks are edited. Say so in the dialog in one short sentence.
- [ ] **Step 3:** Build, check in the app. `git add`.

---

### Task 4: "Used in N" and the question-mark popover

**Files:**
- Create: `WindowsApp/Components/Library/UsageHint.razor`, `UsageList.razor`; `Presentation/Models/UsageText.cs` (the wording, tested)
- Test: `PoE2ItemFilter/UsageTextTest.cs`

**Interfaces:**
- Consumes: `Library.UsedBy(kind, id)`.

- [ ] **Step 1: Write the tests**

```csharp
[Fact] public void Text_None_SaysNotUsed()
[Fact] public void Text_One_IsSingular()
[Fact] public void Text_Many_IsPlural_AndNamesTheKind()   // "Used in 3 groups" for a block, "Used in 2 filters" for a group, "Used in 5 blocks" for a color
```

Use `CountText.Of` (Presentation/Text) for the plural, as the other messages do.

- [ ] **Step 2:** `UsageHint` shows the text with a question-mark icon button; the button opens a popover with `UsageList`: the dependants by name, each a link to its editor. Use the shared tooltip or popover component if the shared library has one (see the earlier tooltip plan, `2026-12-05-tooltip.md`); check before writing one.
- [ ] **Step 3:** Put it on every library row and on the editors' headers. It selects only the count and the list for its own item, so it does not redraw for unrelated edits.
- [ ] **Step 4:** Build, check in the app: delete a group and see the block's count fall. `git add`.

---

### Task 5: Delete with consequences

**Files:**
- Create: `WindowsApp/Components/Library/DeleteItemDialog.razor`; `Presentation/Models/DeleteConsequenceText.cs` (tested)
- Test: `PoE2ItemFilter/DeleteConsequenceTextTest.cs`

- [ ] **Step 1: Write the tests** for the text each kind gives: a color ("N blocks will lose this color and use the game's default"), a block ("will be removed from N groups"), a group ("will be removed from N filters"), and each with zero users ("Nothing uses it").
- [ ] **Step 2:** The dialog shows the text and the `UsageList`, and a "Move to trash" button. Delete is always allowed. It never asks "are you sure" beyond this one dialog. Wire every Delete (library lists, editors, context menus) to it. Removing a block from a group, or a group from a filter, is not a delete: it needs no dialog.
- [ ] **Step 3:** Build, check in the app. `git add`.

---

### Task 6: The trash

**Files:**
- Create: `WindowsApp/Components/Library/{LibraryTrashList,TrashRow}.razor`

- [ ] **Step 1:** The Trash tab lists trashed items newest first, with what a restore brings back ("3 groups use this block again") and Restore, Delete forever (per item), and Empty trash. Restoring an item whose dependency is also in the trash restores the dependency too, and says so first.
- [ ] **Step 2:** Retention is not decided in the spec. Keep everything until the user empties it, and leave the retention setting as a constant in one place (`LibraryDefaults.TrashDays`, unused for now), so the later decision is one change.
- [ ] **Step 3:** Build, check in the app: delete a color in use, see the blocks lose it, restore, see them get it back. `git add`.

---

### Task 7: Check the whole flow in the running app

- [ ] Start from nothing: create colors, a block that uses them, a group that uses the block, a filter that uses the group. Compile and save; the game folder file matches what the filter shows.
- [ ] Use the same group in two filters, edit it, compile both.
- [ ] Delete the block: the group loses it and says so first. Restore it.
- [ ] Export a group, delete the group and its blocks, import the file: all come back, no duplicates on a second import.
- [ ] Resize to the narrow layout the desktop UI spec describes: the lists and the popover still work.

If anything fails, say which step and what the app showed. Do not mark the plan done on a build alone.
