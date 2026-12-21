# Library Colors Table Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Magpie library Colors tab becomes a sortable table with fixed columns and All / Text / Border / Background sub-tabs.

**Architecture:** The sort pieces the media player's tables use move into the shared libraries so Magpie can use them. A small, tested query model (type filter, search, sort) lives in `Noxy.NET.PoE2ItemFilter.Presentation`. The row's menu and dialogs are pulled out of `LibraryRow` into one component used by both `LibraryRow` and the new table row. The sub-tab goes in the address as `?type=`, so the route `library/{Tab?}` is unchanged.

**Tech Stack:** C# / .NET 11, Blazor in MAUI (Windows), Fluxor, xunit v3, Blazor scoped CSS.

**Spec:** `docs/specs/poe2itemfilter/2026-12-17-library-colors-table-design.md`

## Global Constraints

- **Never commit.** After creating a file, `git add` it; leave committing to the user. Steps below say "Stage", not "Commit".
- **No `rm` in repo commands.** Deletions are named in the task and done with the tool for it; the user sees the list first (Task 4 lists them).
- One class per file; value objects with behaviour, no per-page "view" wrappers.
- Razor: no ternaries or `&&` in markup (use named properties or methods); required params are `[EditorRequired]` only; reference-type params use a field with `[AllowNull]`, enums/bools/ints are nullable with a `...Current` property; every `switch` lists every case and impossible cases throw with the reason.
- CSS: lowercase kebab-case classes; child-component classes need `::deep` the full chain; no outer margin on a component root. **Invoke the `blazor-scoped-css` skill before writing any `*.razor.css`.**
- Pages only compose components. Buttons are set `Appearance` explicitly (Ghost / Outlined), never left Filled.
- Float comparisons use a tolerance, never `==`.
- Ask before adding a new CSS variable. The tasks below add none.
- Run tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*TheTest"` (not `dotnet test`).
- Compile-check the Windows app into a scratch folder, the user may have it running: `dotnet build Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp/Noxy.NET.PoE2ItemFilter.WindowsApp.csproj -p:OutDir=$CLAUDE_JOB_DIR/tmp/appout/` (same for the MediaPlayer WindowsApp). There is no way to drive the GUI from the CLI; Razor/CSS can only be compile-checked.

## Review Focus

- Search that matches nothing on a type tab: shows "no color has that name", not the empty-library state; the tab bar stays.
- `?type=` with an unknown value (`?type=foo`) or different case (`?type=TEXT`): opens All / Text, never throws.
- A tab for a type with no colors while the library has colors: shows an empty state for that type, not "no colors yet".
- Sort + type tab + search combined: all three apply, in that order (type, search, sort).
- A color with an empty name: sorts by its shown name ("Unnamed color"), consistent with what the row displays.

---

### Task 1: Move the sort pieces to the shared libraries

The media player owns `TableSort`, `SortKey`, `TableSortDirection` and `SortHeaderCell`; Magpie cannot reference those projects.

**Files:**
- Move: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Models/TableSort.cs` → `Shared/Noxy.NET.Shared/Models/TableSort.cs` (namespace `Noxy.NET.Shared.Models`)
- Move: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Models/SortKey.cs` → `Shared/Noxy.NET.Shared/Models/SortKey.cs` (namespace `Noxy.NET.Shared.Models`)
- Move: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Maui/Models/TableSortDirection.cs` → `Shared/Noxy.NET.Shared.UI/Models/TableSortDirection.cs` (namespace `Noxy.NET.Shared.UI.Models`)
- Move: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp/Components/MediaFiles/SortHeaderCell.razor` and `.razor.css` → `Shared/Noxy.NET.Shared.UI/Components/Table/`
- Move: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/TableSortTest.cs` → `Noxy.NET.Test/Noxy.NET.Test.UnitTest/Shared/TableSortTest.cs` (namespace `Noxy.NET.Test.Shared`, `using Noxy.NET.Shared.Models;`)
- Modify: every file that uses them (find with `grep -rln "TableSort\|SortKey\|SortHeaderCell" --include=*.cs --include=*.razor Noxy.NET.MediaPlayer Noxy.NET.Test`), at least `InviteListQuery.cs`, `AdminRoleModel.cs`, `AdminUserListModel.cs`, `InviteTable.razor`, `AdminRoles.razor`, `AdminUsers.razor`, `MediaFileTable.razor`, `LyricsList.razor`, and the MediaPlayer `_Imports.razor` files (Windows and Android) and test files that name them.

**Interfaces:**
- Produces: `Noxy.NET.Shared.Models.TableSort<TColumn>` and `SortKey` with the exact members they have now; `Noxy.NET.Shared.UI.Models.TableSortDirection.Of<TColumn>(TableSort<TColumn>, TColumn) -> SortDirectionEnum`; component `SortHeaderCell` (params `ChildContent`, `Direction`, `OnClick`) in `Noxy.NET.Shared.UI.Components.Table`.

- [ ] **Step 1:** Run the full unit suite to get the baseline count and result: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`. Expected: all pass.
- [ ] **Step 2:** Move the files above (use `git mv`, which keeps history; it is not a throwaway `rm`). Change only namespaces and `using`s; no behaviour change. `SortHeaderCell` keeps its code and CSS as they are; check that the icon component and `IconSizeEnum` namespaces it needs are available in Shared.UI (they are Shared.UI types).
- [ ] **Step 3:** Fix usings. The MediaPlayer `_Imports.razor` files get `@using Noxy.NET.Shared.Models` and `@using Noxy.NET.Shared.UI.Models` (and `Noxy.NET.Shared.UI.Components.Table`) only if not already there. `TableSortTest` gets the new `using` and namespace.
- [ ] **Step 4:** Build Shared, the MediaPlayer Presentation, the MediaPlayer Windows app (scratch folder) and the Android app project compile check if it builds on this machine (`dotnet build <AndroidApp csproj> -p:OutDir=...`, skip with a note if the workload is missing). Expected: 0 errors.
- [ ] **Step 5:** Run the full unit suite again. Expected: same count and result as Step 1.
- [ ] **Step 6:** Stage: `git add -A Shared Noxy.NET.MediaPlayer Noxy.NET.Test` (moves and edits).

---

### Task 2: The colors query model (tested)

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.Presentation/Models/ColorTabEnum.cs` (`All, Text, Border, Background`)
- Create: `.../Models/ColorTab.cs` (static: `Of(string?)`, `SegmentOf`, `TitleOf`, `TypeOf`, `All`)
- Create: `.../Models/ColorSortEnum.cs` (`Name, Usage, Type`)
- Create: `.../Models/ColorListRow.cs`
- Create: `.../Models/ColorListQuery.cs`
- Modify: `.../Models/FilterLocation.cs` (add `ColorTabPath`)
- Modify: `Noxy.NET.PoE2ItemFilter.Presentation/Resources/PresentationTexts.resx` + `.Designer.cs` (new strings: `ColorTabAll` "All", `ColorTabText` "Text", `ColorTabBorder` "Border", `ColorTabBackground` "Background"; the type words already exist through `FilterColorTypeEnum.ToText()`, reuse that for Text/Border/Background if it returns the same words, otherwise add the four)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/ColorListQueryTest.cs`, `ColorTabTest.cs`, and a new case in `FilterLocationTest.cs`

**Interfaces:**
- Produces:
  - `enum ColorTabEnum { All, Text, Border, Background }`
  - `static class ColorTab`: `IReadOnlyList<ColorTabEnum> All`; `string SegmentOf(ColorTabEnum)` → `"all"`, `"text"`, `"border"`, `"background"`; `ColorTabEnum Of(string? segment)` → case-insensitive, unknown or null is `All`; `string TitleOf(ColorTabEnum)`; `FilterColorTypeEnum? TypeOf(ColorTabEnum)` (null for All).
  - `enum ColorSortEnum { Name, Usage, Type }`
  - `sealed record ColorListRow(FilterColorTypeEnum Type, FilterColor Color, int UsageCount)` with `string NameShown` (the name, or `AppTexts`-free fallback passed in: see below).
  - `sealed record ColorListQuery(ColorTabEnum Tab, string Search, TableSort<ColorSortEnum> Sort)` with `static ColorListQuery Default` (All, empty search, no sort = library order), `WithTab(ColorTabEnum)`, `WithSearch(string?)`, `WithSortClicked(ColorSortEnum)`, `List<ColorListRow> Apply(IReadOnlyList<ColorListRow> rows, string unnamed)` where `unnamed` is the word for an empty name, so the Presentation project needs no app texts.
  - `FilterLocation.ColorTabPath(ColorTabEnum tab)` → `"library/colors"` for All, `"library/colors?type=text"` etc. otherwise.

- [ ] **Step 1: Write failing tests** (xunit, same style as `InviteListQueryTest`):
  - `ColorTabTest`: `Of("text")==Text`, `Of("TEXT")==Text`, `Of("foo")==All`, `Of(null)==All`, `Of("")==All`; `TypeOf(All)` is null, `TypeOf(Border)==FilterColorTypeEnum.Border`; round-trip `Of(SegmentOf(t))==t` for every tab.
  - `ColorListQueryTest`: `Apply` with a Text tab keeps only Text rows; search is case-insensitive substring on the shown name and trims; an empty name matches the `unnamed` word and sorts by it; sort by Name is case-insensitive ascending then descending on the second click then back to library order on the third; sort by Usage uses `UsageCount`; sort by Type orders by `FilterColorTypeEnum` value; ties keep the incoming order (stable); order of operations: type, search, sort (one test with all three); `Default.Apply(rows)` returns rows unchanged in order.
  - `FilterLocationTest`: `ColorTabPath(All)=="library/colors"`, `ColorTabPath(Text)=="library/colors?type=text"`; `FilterLocation.IsLibraryRoot("library/colors?type=text")` is true (the query is ignored by `PathOf`).
- [ ] **Step 2:** Run `-class "*ColorListQueryTest"`, `"*ColorTabTest"`, `"*FilterLocationTest"`. Expected: compile errors / FAIL (types missing).
- [ ] **Step 3:** Implement the types in the files above, following `InviteListQuery` (`Sort.Apply` with `SortKey.Of`, a `switch` listing every `ColorSortEnum` case and throwing `InvalidEnumArgumentException` for others). Resource strings come from the Designer like the other `PresentationTexts` entries.
- [ ] **Step 4:** Run the same classes. Expected: PASS.
- [ ] **Step 5:** Stage the new and changed files (`git add`).

---

### Task 3: One home for the item menu and dialogs

`LibraryRow` holds the three-dots button, the menu (rename, duplicate, publication, delete) and the dialogs. The table row needs the same, so it moves into one component.

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp/Components/Libraries/LibraryItemMenu.razor` (no CSS of its own unless the `more` button style moves with it; if so a `LibraryItemMenu.razor.css`, written after invoking `blazor-scoped-css`)
- Modify: `.../Libraries/LibraryRow.razor` and `LibraryRow.razor.css` (use `LibraryItemMenu`)

**Interfaces:**
- Produces: `<LibraryItemMenu Kind ID Name MenuID RenameTitle OnRename OnDuplicate/>`, parameters with exactly the types `LibraryRow` has today (`LibraryItemKindEnum`, `Guid`, `string`, `string`, `string`, `EventCallback<string>`, `EventCallback`). It renders the `more_vert` ghost button (class `more`, `popovertarget=MenuID`), the `ContextMenu`, `PublicationDialogs`, and the rename and delete dialogs, with the same rules as today (`IsReadOnly` hides rename/delete, publication items from `PublicationMenu.ItemList`). `LibraryRow` keeps its public parameters unchanged, so Blocks, Groups and Filters lists need no edits.

- [ ] **Step 1:** Create `LibraryItemMenu` by moving the injects, the `MenuItemList`, `PublicationItemList`, dialog state and handlers from `LibraryRow` as they are; `LibraryRow` renders `<LibraryItemMenu .../>` where the button and menu were and keeps `Start`, the name link, `LinkStatusLabel` and `End`.
- [ ] **Step 2:** Move/adjust the `.more` size rule so the button is still `--size-control-xs` in `LibraryRow` (use `::deep` for the child component's class, starting the chain at your own element).
- [ ] **Step 3:** Compile-check the Magpie Windows app into a scratch folder. Expected: 0 errors. (By hand later: a Blocks row still opens its menu and the rename/delete dialogs.)
- [ ] **Step 4:** Stage the new files.

---

### Task 4: The colors table and sub-tabs

**Files:**
- Create: `.../WindowsApp/Components/Libraries/LibraryColorTable.razor` + `.razor.css` (the table: sub-tabs, header, rows, empty states)
- Create: `.../Libraries/LibraryColorTableRow.razor` + `.razor.css` (one color as a table row)
- Create: `.../Libraries/ColorSubTabs.razor` + `.razor.css` (the four links, like `LibraryTabs`' nav)
- Modify: `.../Libraries/LibraryTabs.razor` (the Colors case renders `<LibraryColorTable Type="@ColorType"/>`; `LibraryTabs` and `Pages/Library.razor` gain a `[SupplyParameterFromQuery(Name = "type")] string? Type` parameter that is passed down and parsed with `ColorTab.Of`)
- Modify: `.../WindowsApp/Resources/AppTexts.resx` + `.Designer.cs` (new strings: `ColumnValue` "Value", `ColumnUsage` "Used", `ColumnType` "Type", `NoColorOfType` "No {0} colors yet" — reuse `AppTexts.Name` and `AppTexts.Actions` if present)
- Remove (after listing them to the user): `.../Libraries/LibraryColorList.razor`, `LibraryColorRow.razor`, `LibraryColorRow.razor.css` (replaced). `LibraryList.razor` stays, it is used by the other lists; the table reuses its head by adding nothing to it, see Step 2.

**Interfaces:**
- Consumes: `ColorListQuery`, `ColorListRow`, `ColorTab`, `ColorSortEnum` (Task 2); `LibraryItemMenu` (Task 3); `SortHeaderCell`, `TableSortDirection` (Task 1); `LibrarySelectors.SelectColorCollection()`, `Library.UsedBy(LibraryItemKindEnum, Guid)` for the usage count; `UsageHint`, `ColorValueInput`, `ReadOnlyGate`, `LinkStatusLabel`, `Ellipsis`.
- Produces: `<LibraryColorTable Tab="ColorTabEnum"/>`; `<ColorSubTabs Tab="ColorTabEnum"/>`; `<LibraryColorTableRow Row="ColorListRow"/>`.

- [ ] **Step 1: Row component.** `LibraryColorTableRow` renders one `role="row"` whose cells are, in order: value (`ReadOnlyGate` + `ColorValueInput`), name (a link/`Ellipsis` like `LibraryRow`'s `open` plus `LinkStatusLabel`), usage (`UsageHint`), type (`Ellipsis`, rendered only when the tab is All; the column is absent otherwise, not empty), and `LibraryItemMenu`. Rename and duplicate dispatch `RenameColorAction(ID, name)` and `DuplicateColorAction(ID)` as `LibraryColorRow` does today. It selects its own `FilterColor` with `LibrarySelectors.SelectColor(ColorID)` like the old row, so an edit elsewhere only redraws that row.
- [ ] **Step 2: Table component.** Reads `ColorCollectionSelection` and builds `ColorListRow`s (usage count from `StateLibrary.Value.Library.UsedBy(LibraryItemKindEnum.Color, id).Count`), applies `ColorListQuery.Apply`, keeps the query in a field (like `InviteTable`). Layout copies `InviteTable`: a `.scroller` grid with `grid-template-columns` set from a computed property (fixed tracks for value, usage, type and menu; the name takes `minmax(0, 1fr)`), subgrid header and rows (see `InviteTable.razor.css`). Above the grid: `ColorSubTabs`, then the existing head content of `LibraryList` (search box, counts, the `+` button with its menu). Reuse `LibraryList` as the shell if its `.rows` div can be replaced by the grid; otherwise copy its head markup, not its logic, and say so in the code comment. The `+` button: on a type tab it dispatches `AddColorAction(type)` directly; on All it opens the type menu as today. Empty states: library has no colors → `AppTexts.AColorIsKeptHereAnd` as today; the type has none → `NoColorOfType`; search matches nothing → `NoHasThatName`. The sub-tab bar shows in all three.
- [ ] **Step 3: Sub-tabs.** `ColorSubTabs` renders `<nav>` with one `<a>` per `ColorTab.All`, `href=FilterLocation.ColorTabPath(tab)`, `data-selected` and `aria-current` like `LibraryTabs`, styled as smaller, secondary tabs.
- [ ] **Step 4: Wire the address.** `Library.razor` adds the `Type` query parameter; `LibraryTabs` passes it. Changing the sub-tab keeps the Colors tab selected (`LibraryTab.Of` already ignores the query).
- [ ] **Step 5: Texts, then the deletions.** Add the resource strings. Tell the user the three files to remove (`LibraryColorList.razor`, `LibraryColorRow.razor`, `LibraryColorRow.razor.css`), delete them with the Write/Edit-style tool or the user's go-ahead, and grep that nothing still references `LibraryColorList` or `LibraryColorRow`.
- [ ] **Step 6:** Invoke `blazor-scoped-css`, then write the three `.razor.css` files. Fixed column tracks must not depend on content; the Usage track fits "Used in 99 blocks" plus the help button. Row height stays fixed (`--size-control-xl`, as `LibraryRow`).
- [ ] **Step 7:** Compile-check the Magpie Windows app into a scratch folder. Expected: 0 errors. Run the unit suite for PoE2: `-class "*FilterLocationTest"`, `"*ColorListQueryTest"`, `"*ColorTabTest"`. Expected: PASS.
- [ ] **Step 8:** Stage the new files and the edits.

---

### Task 5: Final check

- [ ] **Step 1:** Full unit suite, then the Magpie and MediaPlayer Windows apps compile into scratch folders. Expected: all green, 0 errors.
- [ ] **Step 2:** Hand-check list for the user (GUI can't be driven from here): columns line up with 0, 1 and 99 usages; All shows the Type column and the three type tabs don't; sorting by each header, three clicks cycles; the "?" popover still opens; rename, duplicate, delete, publish from a row; `+` on a type tab adds that type; search plus tab; `library/colors?type=foo` opens All; the media player's invites, users and roles tables still sort.
- [ ] **Step 3:** Add a "Built" section to the spec, then remove this plan and any `docs/temp/ledger-*` of this work (per CLAUDE.md), with the user's go-ahead on the list.
