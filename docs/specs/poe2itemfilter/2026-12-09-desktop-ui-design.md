# Magpie: desktop UI (step 2 of the modernize spec)

Date: 2026-12-09. Status: built (first version, not yet run by hand); to be workshopped in the running app. Replaces the "Desktop UI pass" section of `2026-12-09-modernize-and-windows-app-design.md` where they differ.

## Intent

Make Magpie look and behave like the media player's Windows app instead of the first-version page: dark by default, a sidebar and a main area instead of a header full of buttons, cards that reflow with the width, and far fewer visible buttons. The author wants
to workshop the result in the running app, so this is a first working version, not a final design.

## Goals

- Shell like the media player's `AppLayout`: a sidebar and a main area. Dark theme by default, from the shared theme variables.
- Three layouts by window width, set in a Magpie `breakpoints.css` (the only place a media query is written):
    - wide: both sidebars beside the main area, always shown, no toggles;
    - medium: the left sidebar always shown; the right one slides in over the content (colours, or the selected block's editor);
    - narrow: the main area only; either sidebar slides in over it, one at a time. (Changed 2026-12-09 after the first version: it had "one sidebar at a time" in medium and toggles in every layout.)
- Two pages, each only composing components:
    - **Overview** `/`: one card per filter group in a grid that goes to two or three columns as the main area widens (container query on the main area, as `SectionSettings` does).
    - **Group** `/group/{id}`: the blocks of one group as summary rows; the selected block's editor in the right sidebar, with Rules and Base types as tabs.
- Fewer buttons: frequent actions are ghost buttons, the rest go in context or "more" menus.
- No collapsibles for the block editor or the base-type picker.

## Non-goals

- No data-dependent redesign (base-type catalog, deprecated markers, templates): steps 3 and 4.
- No new file format, no database.
- No browser or phone layout beyond the narrow breakpoint.

## Design

**Left sidebar: the filter.** Filter name; Import group, Import JSON and Export JSON as ghost buttons or a menu; the list of groups. On the overview, clicking a group scrolls to its card. On the group page it switches to that group. The current group is
highlighted. *(Claude's call: the behaviour on the group page.)* Compile and save stays visible as the one primary action. *(Claude's call: where it sits, the top of the sidebar.)*

**Overview card.** Group name, block count, rule count, the blocks' preview chips (a few, then "+n"), the Show/Hide split. Clicking opens the group page. A ghost "more" button holds clone, delete and export. *(Claude's proposal for the content; to workshop.)*

**Group page.** A list of the group's blocks as summary rows: preview chip, name, Show/Hide, "n rules · m base types". Selecting one opens its editor in the right sidebar. In the medium and narrow layouts that sidebar follows the rules above. Block actions
(clone, delete, reorder) are on the row, in a menu.

**Block editor (right sidebar).** Tabs: Rules (the existing keyword and control rows) and Base types. The base-type picker is a search box, a category list and the items, with the selected base types shown as removable chips. It needs more room than the
sidebar gives, so it opens wide (a dialog, or the sidebar widened); the builder picks. The picker keeps today's data source (`IBaseTypeCatalog`) and behaviour.

**Reuse.** Shared components from `Noxy.NET.Shared.UI` wherever one exists. The media player's `BreakpointWatcher` and sidebar logic are in its own WindowsApp project. Reuse by copying into Magpie unless the builder finds a small shared home; any change to a
shared library is called out and asked about first.

## Approaches considered

- *Summaries expanded in place*: cheap, but still a collapsible.
- *Blocks as small cards inside the group card*: everything visible, but tall and busy.
- *Master and detail* (chosen, with the overview and group split the author proposed): nothing nests, and it gives the right sidebar its job. Cost: one block edited at a time.

## Constraints

The repository rules in `CLAUDE.md` and memory apply: no new CSS variable without asking, no inline logic in Razor, pages only compose, kebab-case classes with `::deep` chains, outlined or ghost buttons set per button, fixed row heights, one checkbox style.

## Left to the builder

Breakpoint widths (start from the media player's `45rem` and `1280px`), the picker as dialog or widened sidebar, which home-made components the shared ones replace, hotkeys (save, export), and the guide: add a Magpie section to `docs/UI-GUIDE.md`.

## Open for the workshop

Whether the right sidebar should also hold something on the overview; whether blocks need side-by-side comparison; the card summary content; a theme picker versus dark only (default: dark only until asked).

## Built

2026-12-09.

- Shell: `AppLayout`, `FilterSidebar`, `RightSidebar`, `SidebarToggleButtons`, two `BreakpointWatcher`s (a copy of the media player's), `breakpoints.css` (80rem and 45rem, placeholders). `variables.css` and `app.css` are now the media player's, dark only, plus
  `--font-family-game` (approved).
- State: `FilterShellState` (layout, sidebars, selected block) with tested reducers; `FilterFeatureState.SelectGroupExists` and `SelectGroupIDOfBlock`; `FilterGroup` and `FilterBlock` counts; `CountText`; `BaseTypeDraft`.
- Pages: overview (`GroupOverview`, `GroupCard`) and group (`GroupPage`, `GroupBlockList`, `BlockRow`, `BlockPreviewChip`). Right sidebar: `BlockInspector` with tabs, `BlockRuleEditor` (moved, ghost buttons), `BlockBaseTypes` (chips), `BaseTypePicker`
  (dialog), `ColorEditor` on `TabSet`.
- Removed: `FilterLayout`, `DashboardHeader`, `GroupEditor`, `GroupItemView`, `GroupListView`, `BlockListView`, `BlockEditor`, `BlockBaseTypeSelector`, `BaseTypeGroup`, `BaseTypeItem`, `FormField`, `FormGroup`.
- Ctrl+S and Ctrl+E (`HotkeyWatcher`). `StyleRuleTest` for Magpie (via the media player's scanner with an app-folder parameter).

Differences from this design: group rename is on the group page; chips of selected base types are on the Base types tab, not in the dialog; delete confirmation is the context menu's click-again.

Not verified by running the app: everything visual (layouts, scrim, card reflow, scroll-to-card, dialog, icons). Left for the workshop: the open questions above, `FormField`-style label layout for the rule controls, preview chip font size scaling.

## Changed after the first build (2026-12-09)

- The block editor moved from the right sidebar into the group page, below the list of blocks. The right sidebar holds the colors only (they belong to the whole filter).
- A group in the left sidebar always opens its page (no scroll-to-card); the open group lists its blocks indented under it. The chosen block is in the address (`/group/{id}/block/{id}`); without one the first block is edited. `FilterShellState` no longer holds
  a selected block; a page change closes a left sidebar that lies over the content.
- Block rows have no drag handle: the whole row drags. The "⋮" of a group row, a block row and a card shows on hover, on focus and on the active row.
- The preview chip lies on the game's ground texture (`itembg.png`), takes its block as a parameter, and sets only the block's colors and font size inline (`BlockPreview`).
- The block editor has three tabs: Rules (conditions only), Base types and Styling. Styling lists every styling type already, so nothing is added: text, border and background color are a select that starts at `[Default]` (no rule); font size, beam effect and
  minimap icon have a checkbox that adds or removes the rule; alert sound and drop sound are radio groups, because a block can only have one of each (`FilterBlock.WithAlertSound`, `WithDropSound`; `DisableDropSound` and `EnableDropSound` can never both be
  set). The radios stand in a column under the name on the left, and the value of the chosen alert sound (its number or file) sits on the right.
- A rule is one line: keyword and value, then remove; the whole row drags, except presses on a control (`FilterSelector`), so there is no handle. Header rows of the three tabs have the same padding; "Add rule" and "Choose" are highlighted outlined buttons,
  "Clear all" a red outlined one.
- Previews are the same width for every block (0.8 of a column) and as high as an input; the name is cut inside them. Cards on the homepage grow to 1.5 columns and no further.

**Open (from the plan).** The layout was only spot-checked by window capture.
