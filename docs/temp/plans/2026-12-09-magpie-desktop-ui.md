# Magpie desktop UI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give Magpie the media player's look and a sidebar-and-main shell: dark by default, three width layouts, an overview page of group cards and a group page whose selected block is edited in the right sidebar.

**Architecture:** The shell, the two pages and the sidebar contents are new Razor components in `Noxy.NET.PoE2ItemFilter.WindowsApp`; the small amount of logic that can be wrong (which sidebars are open at which width, what a card summarises) lives in Fluxor state and the Domain models and is unit-tested. Everything else is compile-checked and listed for the user to check by hand.

**Tech Stack:** .NET 10, MAUI Blazor Hybrid, Fluxor, `Noxy.NET.Shared.UI` (Button, ContextMenu, CardGrid, TabSet, Section, Dialog), xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-09-desktop-ui-design.md` (and `2026-12-09-modernize-and-windows-app-design.md` for the project layout).

## Global Constraints

- Projects as built in step 1: `Noxy.NET.PoE2ItemFilter.{Domain,Application,Persistence,Storage,Presentation,WindowsApp}`; tests in `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/`. Razor, CSS and `wwwroot` live only in `WindowsApp`; `Presentation` has no Razor.
- Never commit; `git add` new files, `git mv` moves. No `rm`: name every file to delete to the user as its own step first. No new CSS variable without asking the user (use the ones in the shared `variables.css`). No literal sizes or colours in CSS.
- Razor and CSS rules: no ternaries or `&&` in markup (named methods or properties); pages only compose components (no CSS, no JS, no logic in `Pages/`); `EditorRequired` for required parameters; kebab-case lowercase class names, root type-name class excepted; a class on a child component needs `::deep` starting from your own element (use the skill `blazor-scoped-css` before writing any `*.razor.css`); components set no outer margin; buttons set `Appearance` (Ghost for frequent, Outline otherwise; never Filled except the one primary action); fixed row heights; one checkbox style (`InputControlCheckbox`); a bool in a `data-*` attribute is passed as the bool and selected as `[attr]`; no `Async` suffix without a sync twin; one class per file (Fluxor state with its actions may share).
- Layout widths (placeholders, the user will tune them): narrow `max-width: 45rem`, medium `max-width: 80rem` (the media player's compact limit is 1280px). Flags in `breakpoints.css`: `--layout-narrow`, `--layout-medium`. Media queries are written only in `breakpoints.css`.
- Running tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest` (`-- -class "*Name"` filters). The MAUI host builds with SDK 10 from the scratchpad folder `sdk10` (holds `global.json` pinning 10.0.404): `dotnet build <abs csproj> -f net10.0-windows10.0.19041.0 -p:OutDir=<scratchpad>\<name>\`. Do not add a `global.json` to the repo. The GUI cannot be driven from the CLI: Razor and CSS are compile-checked and listed for the user in Task 8.
- The user wants to workshop the result: build a working first version of the design, do not polish.

## Review Focus

- A window dragged across all three widths while a block is selected: the selection and the open sidebars stay consistent, and the narrow overlay never leaves both sidebars open (Task 2 reducer tests).
- A selected block that is then deleted, or whose group is deleted: the right sidebar falls back to Colors, and the group page for a missing group id shows an empty state with a link to the overview, never an exception (Task 5 test on the lookup, Task 8 hand check).
- A group with no blocks, no rules or no base types: the card and row summaries read "0 rules", "0 base types" and show no chips, no divide-by-zero or empty-string artefacts (Task 1 tests).
- A group or filter name that is empty or very long: truncated with `Ellipsis`, never wraps the card or the sidebar (Task 8 hand check).
- Cancel or Escape in the base-type dialog and the delete confirmation changes nothing (Task 6, Task 8 hand check).

---

### Task 1: Summaries on the models

**Files:**
- Modify: `Noxy.NET.PoE2ItemFilter.Domain/Models/FilterBlock.cs`, `FilterGroup.cs`
- Test: `Noxy.NET.Test.UnitTest/PoE2ItemFilter/FilterSummaryTest.cs`

**Interfaces:**
- Produces: `FilterBlock.RuleCount: int`, `FilterBlock.BaseTypeCount: int`; `FilterGroup.BlockCount: int`, `FilterGroup.RuleCount: int` (sum over blocks), `FilterGroup.ShowCount: int`, `FilterGroup.HideCount: int` (blocks with `IsShow` true / false). Read-only expression-bodied properties, grouped per CLAUDE.md memory rule.

- [ ] **Step 1: Write `FilterSummaryTest`:** `Group_WithNoBlocks_HasAllCountsZero`; `Block_CountsItsRulesAndBaseTypes` (2 rules, 3 base types → 2, 3); `Group_SumsRulesOverBlocks`; `Group_SplitsShowAndHide` (3 show, 1 hide → `ShowCount` 3, `HideCount` 1, `BlockCount` 4, and `ShowCount + HideCount == BlockCount`).
- [ ] **Step 2: Run** `-- -class "*FilterSummaryTest"`; expect compile failure.
- [ ] **Step 3: Add the properties** to the two records (they are derived, not serialised: mark `[JsonIgnore]` if the store's serializer would otherwise write them; check with `FilterStoreTest`).
- [ ] **Step 4: Run the whole suite.** Expected: all pass, goldens unchanged. Stage.

### Task 2: Shell state

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter.Presentation/Features/Shell/FilterShellState.cs` (state, `FilterShellLayoutEnum` and all actions and reducers in the file, as the Fluxor memory rule allows)
- Test: `Noxy.NET.Test.UnitTest/PoE2ItemFilter/FilterShellTest.cs`

**Interfaces:**
- Produces: `enum FilterShellLayoutEnum { Wide, Medium, Narrow }`; `[FeatureState] record FilterShellState { FilterShellLayoutEnum Layout = Wide; bool LeftOpen = true; bool RightOpen = true; Guid? SelectedBlockID = null; }`; actions `ShellLayoutChangedAction(FilterShellLayoutEnum Layout)`, `ShellLeftToggledAction`, `ShellRightToggledAction`, `ShellBlockSelectedAction(Guid BlockID)`, `ShellBlockClearedAction`; static `ShellReducers` with one `[ReducerMethod]` each.
- Rules (the reducers): in Wide both sidebars may be open. In Medium and Narrow at most one is open: toggling one open closes the other. Entering Medium or Narrow with both open closes the right one. Entering Wide opens both. `ShellBlockSelectedAction` sets `SelectedBlockID` and opens the right sidebar (closing the left in Medium or Narrow). `ShellBlockClearedAction` sets it null.

- [ ] **Step 1: Write `FilterShellTest`** (pure reducer calls): `Wide_ToggleLeft_KeepsRightOpen`; `Medium_OpeningRight_ClosesLeft`; `Medium_OpeningLeft_ClosesRight`; `Narrow_Toggle_NeverLeavesBothOpen` (loop over every start state and both toggles); `LayoutChanged_ToMedium_WithBothOpen_ClosesRight`; `LayoutChanged_ToWide_OpensBoth`; `BlockSelected_OpensRight_AndClosesLeftWhenNotWide`; `BlockCleared_ClearsSelection`; `LayoutChanged_KeepsSelection`.
- [ ] **Step 2: Run, expect failure. Step 3: Implement. Step 4: Run the suite, expect pass. Stage.**

### Task 3: Foundation: theme, variables, breakpoints

**Files:**
- Modify: `WindowsApp/wwwroot/css/variables.css` (replace by the content of `Noxy.NET.MediaPlayer.WindowsApp/wwwroot/css/variables.css`; Magpie's copy is the old diverged one), `wwwroot/css/app.css` (the media player's base rules: scrollbars, `html`/`body`/`#app` flex column, `a`, headings, `.text-ellipsis`; keep Magpie's `@font-face` for Fontin if any component uses it), `wwwroot/index.html`
- Create: `WindowsApp/wwwroot/css/breakpoints.css`
- Create: `WindowsApp/Components/Layouts/BreakpointWatcher.razor` and `.razor.js` (copy of the media player's; note in the final report that a shared home is a later decision)
- Create: `Noxy.NET.Test.UnitTest/PoE2ItemFilter/StyleRuleTest.cs` (a Magpie copy of the media player's `StyleRuleTest` and the fixture classes it needs, pointed at `Noxy.NET.PoE2ItemFilter.WindowsApp`)

**Interfaces:**
- Produces: custom properties `--layout-narrow` and `--layout-medium` set to `1` in `breakpoints.css` inside the two `max-width` queries above; `<BreakpointWatcher Flag="--layout-narrow" OnChanged="...">` as the media player's.

- [ ] **Step 1: Dark by default.** After the `color-scheme: light dark` block in `variables.css` add `:root { color-scheme: dark; }` (the file's own comment describes this for a project without a light theme); keep `:root[theme="Light"]` working. No theme picker.
- [ ] **Step 2: Copy `StyleRuleTest` and its fixtures** into `PoE2ItemFilter/Fixtures`, run it on the new base files. Expected: passes for `app.css`, `variables.css`, `breakpoints.css`; failures in existing Magpie `*.razor.css` files are listed, not fixed here (each later task fixes the files it replaces; Task 7 fixes the rest).
- [ ] **Step 3: `index.html`:** link `breakpoints.css`; keep `Magpie.styles.css`.
- [ ] **Step 4: Build the host** (SDK 10). Expected: 0 errors. Stage.

### Task 4: The shell and the left sidebar

**Files:**
- Create: `WindowsApp/Components/Layouts/AppLayout.razor` and `.razor.css`, `FilterSidebar.razor` and `.razor.css`, `SidebarToggleButtons.razor`
- Modify: `Components/Layouts/MainLayout.razor` (keeps `<RecoveryOffer/>`), `Pages/Home.razor` (layout becomes `AppLayout`)
- Move to delete later (Task 7): `Visuals/FilterLayout.*`, `Compositions/DashboardHeader.*`, `Compositions/GroupEditor.*`

**Interfaces:**
- Consumes: Task 2's state and actions; Task 3's `BreakpointWatcher`; `FilterFeatureState.SelectGroupList()`, `FilterFeatureReducers.{ImportGroupAction, ImportFilterAction, ExportFilterAction, SaveFilterAction, SetGroupAction, ...}` as today.
- Produces: `AppLayout` (`@layout MainLayout`): `<aside data-open=left>`, `<main>`, `<aside data-open=right>`. Its `RightContent` is a `RenderFragment` cascaded from the page: `[CascadingParameter]`-free design: pages render into the layout through a small `LayoutBody` pattern the builder picks (named sections or a cascading `AppLayout` reference with a `SetRight(RenderFragment)`); the contract is only that a page can supply the right sidebar's content and that it clears when the page goes. It hosts two `BreakpointWatcher`s that dispatch `ShellLayoutChangedAction` (`--layout-narrow` → Narrow; else `--layout-medium` → Medium; else Wide). In Narrow the open sidebar is positioned over the content with a scrim; clicking the scrim dispatches the toggle for it. `SidebarToggleButtons`: two ghost icon buttons (`left_panel_open`, `right_panel_open`; check the glyph exists in the bundled icon font) that dispatch the toggles, shown in the main area's top bar in Medium and Narrow only.
- `FilterSidebar`: filter name (`Ellipsis`), a ghost "more" button with a `ContextMenu` holding Import group, Import JSON, Export JSON, one `Button` (Appearance Outline, Status as the guide says for a primary action) "Compile and save" that dispatches `SaveFilterAction`, then the list of groups as links (`NavLink` to `group/{id}`; on the overview the click instead scrolls to the card: `href="#group-{id}"` with the `GroupItemView`-style element id `FilterGroup.ToGroupID()` already provides), the current group highlighted, an "Add group" ghost button at the list header.
- [ ] **Step 1: Build `AppLayout` and its CSS** (flex row; widths from `--size-layout-sidebar` and `--size-column`; sidebars `overflow: auto`; the narrow overlay uses `position: absolute` inside `.content`).
- [ ] **Step 2: Build `FilterSidebar`;** the group list is sortable with `SortableList` as `GroupEditor` was (`MoveGroupToIndexAction`).
- [ ] **Step 3: Build and run the whole suite.** Expected: 0 errors, tests pass. Stage.

### Task 5: Overview and group pages

**Files:**
- Create: `WindowsApp/Components/Groups/GroupCard.razor` and `.razor.css`, `GroupOverview.razor` and `.razor.css`, `GroupPage.razor` hosting component `GroupBlockList.razor` and `.razor.css`, `BlockRow.razor` and `.razor.css`, `BlockPreviewChip.razor` and `.razor.css`
- Create: `WindowsApp/Pages/Group.razor` (`@page "/group/{ID:guid}"`)
- Modify: `Pages/Home.razor` (composes `GroupOverview`)

**Interfaces:**
- Consumes: Task 1's counts; `FilterFeatureState.SelectGroup(Guid)`, `SelectBlock`, `SelectPreviewStyle`; Task 2's `ShellBlockSelectedAction`.
- Produces: `GroupCard([EditorRequired] Guid GroupID)`: `Section`-style card with `container-type: inline-size` like `SectionSettings`; title (`Ellipsis`), "n blocks · m rules", up to five `BlockPreviewChip`s then "+k", "Show a · Hide b"; the whole card navigates to `group/{id}`; a ghost "more" button with a `ContextMenu`: Clone, Export, Delete (Delete asks through the shared `MessageBox` or `ButtonConfirm`, whichever the media player uses for deleting a playlist). `GroupOverview`: `CardGrid` of `GroupCard`s with `--size-column` as the minimum width so two or three columns appear as the main area widens, plus an empty state when there are no groups. `BlockPreviewChip([EditorRequired] Guid GroupID, [EditorRequired] Guid BlockID)`: the preview item styled by `SelectPreviewStyle`. `BlockRow([EditorRequired] Guid GroupID, [EditorRequired] Guid BlockID)`: fixed-height row: drag handle, chip, name (`Ellipsis`), Show/Hide marker, "n rules · m base types", selected state as `data-selected`; click dispatches `ShellBlockSelectedAction`; ghost "more" menu: Clone, Delete. `GroupBlockList`: the blocks of one group in a `SortableList` (as `BlockListView` and `MoveBlockToIndexAction` do today), an "Add block" ghost button, an inline-editable group name. `Group.razor` shows `EmptyState` with a link to `/` when the id is unknown.
- [ ] **Step 1: Build the components,** following the markup rules. **Step 2: Build the host and run the suite.** Expected: 0 errors; pass. Stage.

### Task 6: The right sidebar: block editor, base types, colours

**Files:**
- Create: `WindowsApp/Components/Inspector/BlockInspector.razor` and `.razor.css`, `BaseTypePicker.razor` and `.razor.css`, `BaseTypeChip.razor`
- Modify: `Compositions/BlockRuleEditor.razor` and `.css` (move to `Inspector/`, ghost remove buttons, header buttons into a menu), `ColorEditor.razor` and `.css` (the home-made tab list becomes `TabSet`; ghost buttons)
- Reuse unchanged: `RuleComponentDispatcher`, `FilterIntCondition`, `FilterRarityCondition`, `InputControlBeamEffect`, `InputControlMinimapIcon` unless they fail the CSS check

**Interfaces:**
- Consumes: Task 2's `SelectedBlockID`; `IBaseTypeCatalog.BaseTypes`; `FilterFeatureReducers.SetBlockAction`.
- Produces: `BlockInspector([EditorRequired] Guid GroupID)`: when `SelectedBlockID` is set and exists in the group, a `TabSet` with three `TabPage`s: Rules (`BlockRuleEditor`), Base types (`BaseTypePicker`), Colors (`ColorEditor`); when no block is selected or the block no longer exists, only `ColorEditor`. The overview's right sidebar is `ColorEditor` alone. `BaseTypePicker`: a search `InputControlText` (200 ms delay as today), a list of categories with the number selected in each, the items of the chosen category as `InputControlCheckbox` rows, "select all in category", and the selected base types as removable `BaseTypeChip`s above the list; opens in a shared `Dialog` ("Base types") from a button on the Base types tab, which itself shows only the chips and a count. Closing with Escape or Cancel changes nothing: edits apply on "Apply". Same data and set semantics as `BlockBaseTypeSelector` (a `HashSet<string>` on the block).
- [ ] **Step 1: Build `BlockInspector` and the colours tabs. Step 2: Build `BaseTypePicker`** (port the filtering from `BlockBaseTypeSelector.UpdateFilteredGroupCollection` and the select-all from `BaseTypeGroup`; those two are deleted in Task 7). **Step 3: Build and run the suite.** Expected: 0 errors; pass. Stage.

### Task 7: Remove the old components, fix leftover CSS

- [ ] **Step 1: Name the files to the user and ask before deleting:** `Visuals/FilterLayout.*`, `Visuals/FormGroup.*` and `Visuals/FormField.*` if nothing uses them any more, `Compositions/DashboardHeader.*`, `GroupEditor.*`, `GroupItemView.*`, `GroupListView.*`, `BlockListView.*`, `BlockEditor.*`, `BlockBaseTypeSelector.*`, `BaseTypeGroup.*`, `BaseTypeItem.*`. Check each with `git grep` first and keep what is still used.
- [ ] **Step 2: Delete after approval. Step 3: Run `StyleRuleTest`; fix every remaining Magpie `*.razor.css` failure** with existing variables (ask before any new one).
- [ ] **Step 4: Search:** `git grep -n "btn-header\|Collapsible" -- Noxy.NET.PoE2ItemFilter` returns nothing. Build the host; run the suite. Stage.

### Task 8: Hotkeys, guide, hand-check list

**Files:**
- Create: `WindowsApp/Components/Layouts/HotkeyWatcher.razor` and `.razor.js` (Ctrl+S dispatches `SaveFilterAction`, Ctrl+E dispatches `ExportFilterAction`; modelled on the media player's watcher but without its hotkey catalog; Magpie has no hotkey settings)
- Modify: `docs/UI-GUIDE.md` (a "Magpie" section: shell, breakpoints, cards, ghost and menu rules), `docs/specs/poe2itemfilter/2026-12-09-desktop-ui-design.md` ("Built" section), the modernize spec's status line

- [ ] **Step 1: Hotkeys. Step 2: Guide and spec. Step 3: Final build of the host and the whole suite. Step 4: Report the hand check** in the running app: dark on start; the three layouts as the window narrows (both sidebars; one at a time; overlay with scrim); cards go to two and three columns as the main area widens, and a sidebar opening reflows them; clicking a group in the sidebar scrolls to its card on the overview and switches group on the group page; a card opens its group; block rows summarise correctly and select; the right sidebar edits rules, base types (Apply and Cancel) and colours; deleting the selected block falls back to Colors; an unknown `/group/…` shows the empty state; import, export, compile and save from the menu and with Ctrl+S, Ctrl+E; the recovery offer still appears; icons and fonts load offline.
