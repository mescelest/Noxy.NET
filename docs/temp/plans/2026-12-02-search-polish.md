# Search box and Search page polish Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix Enter acting on the first result, keep the search box field fixed near the top, and rework the Search page (tabs, header button, field in body, adaptive result cards).

**Architecture:** Razor + scoped CSS changes in the media player App only. No shared-library change. Container queries for the card layout (as `SectionSettings`/`SettingText`).

**Tech Stack:** Blazor (Razor components, scoped CSS), Fluxor, xUnit.

**Spec:** `docs/specs/mediaplayer/2026-12-02-search-polish-design.md`

## Global Constraints

- Component CSS has no colour, font-family, duration or size literals (`StyleRuleTest`); use tokens from `wwwroot/css/variables.css`. No new CSS variable without asking the user.
- CSS class names lowercase kebab-case (root type-name class excepted).
- UI text from `AppTexts` (reuse `SearchTabAdd` for "New search"). Never commit; `git add` new files.
- One class per file; required parameters use `[EditorRequired]`.

## Review Focus

- Enter on a non-first row (artist/album) opens that row, not the first.
- Enter on the "show in page" row still goes to the page.
- A query that really changed still selects the first result.
- Only one group has results: its card takes the row.
- Many tabs: the strip scrolls, the close button stays reachable.

---

### Task 1: Enter acts on the selected row

**Files:** Modify `Components/Search/SearchBoxContent.razor` (`ChangeQuery`).

- [ ] **Step 1:** In `ChangeQuery(string? query)`, return early when the new text equals `_query` and a result was already searched (`_result` produced for it), so the commit that Enter causes keeps `_selected`. A changed text keeps the current behaviour (search, select first).
- [ ] **Step 2:** Build the App (see `reference_running-tests-and-app-build`): expect no errors. There is no component test harness; verified by hand.

### Task 2: Box keeps its field fixed near the top

**Files:** Modify `Components/Search/SearchBoxContent.razor.css`; `Components/Search/SearchBox.razor` if a dialog hook is needed.

- [ ] **Step 1:** Make the box a fixed-height column: the list area (`.list`) always occupies its reserved height (`--size-dialog-list-height`) instead of being `hidden` when there is no query; the empty area is simply blank. Remove the `hidden` toggle effect on layout.
- [ ] **Step 2:** Anchor the dialog near the top: style the `[data-search-box]` dialog with `margin-top` from existing gap tokens and `margin-bottom: auto` so it does not centre vertically.
- [ ] **Step 3:** Build; by hand: typing grows results downwards, the field never moves.

### Task 3: Tab strip and header button

**Files:** Create `Components/Search/SearchNewIcon.razor` (+ `.razor.css`); modify `Pages/Search.razor`, `Pages/Search.razor.css`.

**Interfaces:** Produces `<SearchNewIcon/>`: a `search` MaterialIcon with a small `add` icon badge over its corner.

- [ ] **Step 1:** Create `SearchNewIcon` (relative wrapper, `search` icon `--size-icon-sm`, `add` icon `--size-icon-xxs` absolutely positioned at the bottom-end corner, on a surface-coloured backing so it reads).
- [ ] **Step 2:** In `Search.razor` header: `PageHeader` gets an `EndContent` (check `PageHeader`'s parameters) with a small `Button` (Outline) holding `<SearchNewIcon/>` and the text `AppTexts.SearchTabAdd`, `@onclick="Add"`; text hidden under `@container style(--layout-narrow: 1)`. Remove the header `CenterContent` field and the `.tab-add` button.
- [ ] **Step 3:** Move the `InputControlText` into the body, above the results, as a `search-field` row; keep `ChangeQuery`, `QueryShown`.
- [ ] **Step 4:** Restyle tabs in `Search.razor.css`: each `.tab` filled (`--color-offset-primary-md`), bordered with `--color-offset-primary-lg`, radius top only, `min-width`/`max-width` from `--size-column`-based calc, selected tab uses `--color-primary` fill and `--color-highlight` top/bottom accent joined to the content area; close button small and inside, full opacity on the selected tab and on hover. Strip `overflow-x: auto`, no stretching.
- [ ] **Step 5:** Build; by hand: many tabs scroll, close works, new search button creates a tab.

### Task 4: Adaptive result cards

**Files:** Modify `Components/Search/SearchResultView.razor` and `.razor.css`.

- [ ] **Step 1:** Wrap each group (`section.group`) as a card: border `--size-border-width-sm solid --color-offset-primary-lg`, radius `--size-border-radius-lg`, padding `--size-gap-xs`, title row, and a body (`.card-body`) with `max-height` from `--size-card-height` and `overflow-y: auto`.
- [ ] **Step 2:** `.others` becomes the container (`container-type: inline-size`) with a grid: wide = 3 equal columns; medium = two columns where the playlists card spans both (`grid-column: 1 / -1`); narrow = one column. Breakpoints via `@container (width < …rem)` like `SettingText.razor.css`. When fewer than three groups exist the cards share the row (use `auto-fit`/`:only-child`/count-agnostic rules so a lone card is full width).
- [ ] **Step 3:** Leave a small gap (`--size-gap-xs`) between the `.others` block and the tab strip/field above and the table below.
- [ ] **Step 4:** Build; by hand: three widths, one/two groups only, scroll inside a card.

### Task 5: Verify

- [ ] **Step 1:** Run the unit tests (`StyleRuleTest` must pass): `dotnet test Noxy.NET.Test/Noxy.NET.Test.UnitTest --filter StyleRuleTest`; expect all pass.
- [ ] **Step 2:** `git add` any new files (`SearchNewIcon.razor`, `SearchNewIcon.razor.css`, this plan). No commit.
