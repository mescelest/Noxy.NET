# Table Columns Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Library and Playlist tables get fixed, draggable column widths and choosable columns, kept per device, with overflowing artist and genre names behind a "…" popover.

**Architecture:** The logic (layout model, grid template text, storage, name lookup, duration text) lives in `Noxy.NET.MediaPlayer.Presentation` as pure code and a Fluxor feature, unit tested there. `MediaFileTable` (App) reads the layout of its `Kind` from that feature, renders the grid from it, and adds a header context menu, resize handles and an overflow popover. Artist and genre names are looked up by ID in `FeatureMetadataListState`.

**Tech Stack:** C# 14 / .NET MAUI Blazor, Fluxor, xUnit v3, JS modules collocated with the razor component.

**Spec:** `docs/specs/mediaplayer/2026-11-29-table-columns-design.md`

## Global Constraints

- No commits (project rule): `git add` new files, never `git commit`. Steps that say "stage" mean `git add`.
- Pre-production: no compatibility with older stored values; a missing or unreadable stored value means the defaults.
- Mediaplayer UI text says "song", never "media file" or "track".
- A new CSS variable needs the user's approval first: do not add one. Remove `--table-columns-library` (unused after Task 4); leave `--table-track-*` (Organise uses them) and `--table-columns-queue`.
- Organise keeps its fixed `ColumnList` and auto-sized grid. The Queue (`QueueList`) is not touched.
- One class per file, except Fluxor state types that belong together (see `Features/Shell/`).
- A failed preference read or write is logged with the exception type only and never stops the app (as `FeatureShellEffects`).
- Texts go in `AppTexts.resx` and `AppTexts.Designer.cs` (both are checked in; add the entries to both).
- Verification command for tests: `dotnet test Noxy.NET.Test/Noxy.NET.Test.UnitTest --filter <name>`.

## Review Focus

- A stored layout whose shown set lacks Select or Title (hand-edited or corrupt) still shows both.
- A stored width of 0, a negative number, or a huge number is clamped to the column's min and max.
- Stored JSON with an unknown column name, a wrong type, or a non-JSON string gives the defaults, never an exception.
- The user hides every hideable column: only Select and Title remain and the grid is still valid.
- A song with an artist or genre ID that is not in the metadata state, or with no artists at all, shows an empty cell, not an error.
- A duration of 24 hours or more, a duration of zero, and a missing duration format sensibly.
- "Reset columns" and the device reset (`DeviceResetService.ResetPreferences`) both remove the stored layouts and put the defaults in state.
- Library and Playlist layouts are independent: changing one does not change the other.

---

### Task 1: Layout model, grid template and storage text

**Files:**
- Move: `Noxy.NET.MediaPlayer.App/Enums/MediaFileTableColumnEnum.cs` → `Noxy.NET.MediaPlayer.Presentation/Enums/MediaFileTableColumnEnum.cs` (namespace `Noxy.NET.MediaPlayer.Presentation.Enums`), add `Duration` after `Genre`. Fix usings in `MediaFileTable.razor`, `Organise.razor` and anywhere else the compiler reports.
- Create: `Noxy.NET.MediaPlayer.Presentation/Enums/TableKindEnum.cs` (`Library`, `Playlist`)
- Create: `Noxy.NET.MediaPlayer.Presentation/Models/TableLayout.cs`
- Create: `Noxy.NET.MediaPlayer.Presentation/Extensions/TableLayoutExtension.cs`
- Create: `Noxy.NET.MediaPlayer.Presentation/Services/TableLayoutSerializer.cs` (static class)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/TableLayoutTest.cs`

**Interfaces:**
- Produces:
  - `public sealed record TableLayout(IReadOnlySet<MediaFileTableColumnEnum> ShownSet, IReadOnlyDictionary<MediaFileTableColumnEnum, int> WidthMap)`, with `static TableLayout Default`.
  - Extension members on `TableLayout` (in `TableLayoutExtension`):
    - `List<MediaFileTableColumnEnum> ColumnList()`: shown columns in enum order; Select and Title are always included.
    - `int WidthOf(MediaFileTableColumnEnum column)`: stored width clamped to the column's min and max, or its default; only meaningful for resizable columns.
    - `TableLayout WithShown(MediaFileTableColumnEnum column, bool shown)`: no-op for a column that is not hideable.
    - `TableLayout WithWidth(MediaFileTableColumnEnum column, int widthPixel)`: clamps; no-op for a column that is not resizable.
    - `string ToGridTemplate()`: one track per shown column, in order.
  - `Noxy.NET.MediaPlayer.Presentation/Models/TableColumnInfo.cs`, a static class with `static bool IsHideable(MediaFileTableColumnEnum)`, `static bool IsResizable(MediaFileTableColumnEnum)`, `static int MinWidth(...)`, `static int MaxWidth(...)`, `static int DefaultWidth(...)`.
  - `TableLayoutSerializer.ToText(TableLayout layout): string` and `TableLayoutSerializer.TryParse(string? text): TableLayout?` (null for anything unreadable).
  - `PresentationConstants.TableLayoutKeyPrefix = "tableLayout."`; the key of a table is `TableLayoutKeyPrefix + kind` (for example `tableLayout.Library`).

Values (my calls, spec leaves them to the builder):

| Column | Default shown | Resizable | Default px | Min px | Max px |
|---|---|---|---|---|---|
| Select | yes | no | n/a | n/a | n/a |
| State | yes | no | n/a | n/a | n/a |
| Title | yes | no | fills the rest | n/a | n/a |
| Artist | yes | yes | 200 | 96 | 800 |
| Album | yes | yes | 200 | 96 | 800 |
| Genre | yes | yes | 160 | 96 | 800 |
| Duration | yes | yes | 80 | 64 | 200 |
| Year | no | yes | 80 | 64 | 200 |
| Added | no | yes | 120 | 80 | 300 |

Grid template tracks: Select `var(--table-track-select)`, State `var(--table-track-state)`, Title `minmax(12rem, 1fr)`, any resizable column `var(--column-width-<Name>, <px>px)` (the custom property is set by the drag in Task 5; no stylesheet defines it, and it needs no approval because it is set inline by script).

- [ ] **Step 1: Write the failing tests** in `TableLayoutTest.cs` (name → assertion):
  - `Default_ShowsSelectStateTitleArtistAlbumGenreDuration`: `Assert.Equal([Select, State, Title, Artist, Album, Genre, Duration], TableLayout.Default.ColumnList())`.
  - `ColumnList_AlwaysHasSelectAndTitle_EvenWhenTheShownSetLacksThem`: layout with `ShownSet = {Artist}` → list starts `[Select, Title, Artist]`.
  - `WithShown_HidesAndShowsAHideableColumn`; `WithShown_IgnoresSelectAndTitle` (hide Title → still in `ColumnList()`).
  - `WithWidth_ClampsToMinAndMax` (Artist 0 → 96, -5 → 96, 99999 → 800, 300 → 300); `WithWidth_IgnoresAColumnThatIsNotResizable` (Title, State).
  - `WidthOf_ClampsAStoredValueOutsideTheRange` (map `{Artist: 5}` → 96).
  - `ToGridTemplate_Default_IsExact`: equals `"var(--table-track-select) var(--table-track-state) minmax(12rem, 1fr) var(--column-width-Artist, 200px) var(--column-width-Album, 200px) var(--column-width-Genre, 160px) var(--column-width-Duration, 80px)"`.
  - `ToGridTemplate_WithEveryHideableColumnHidden_IsSelectAndTitleOnly`: `"var(--table-track-select) minmax(12rem, 1fr)"`.
  - `Serializer_RoundTrips` (hide Genre, show Year, Artist width 300 → `TryParse(ToText(x))` has equal `ColumnList()` and `WidthOf(Artist) == 300`).
  - `Serializer_TryParse_ReturnsNull_ForUnreadableText` as a `[Theory]` over `null`, `""`, `"not json"`, `"[]"`, `"{\"shown\":5}"`.
  - `Serializer_TryParse_IgnoresUnknownColumnNames`: `{"shown":["Artist","Nope"],"width":{"Nope":10,"Artist":120}}` → `ColumnList()` is `[Select, Title, Artist]`, `WidthOf(Artist) == 120`.
- [ ] **Step 2: Run** `dotnet test Noxy.NET.Test/Noxy.NET.Test.UnitTest --filter TableLayoutTest`. Expected: compile failure / FAIL (types do not exist).
- [ ] **Step 3: Move the enum, add `Duration`, create `TableKindEnum`, `TableLayout`, `TableColumnInfo`, `TableLayoutExtension`, `TableLayoutSerializer`, and the constant** with the signatures above. The stored text is JSON of the shape `{"shown":["Artist",...],"width":{"Artist":300}}` written with `System.Text.Json`; parse into plain string and int types and map names with `Enum.TryParse` so unknown names are dropped. `ShownSet` of `Default` is the "Default shown" column of the table.
- [ ] **Step 4: Run** the same filter, then `dotnet build` for the whole solution. Expected: tests PASS; the build is green (App usings fixed after the enum move).
- [ ] **Step 5: Stage** the new and moved files with `git add`.

---

### Task 2: Fluxor feature for the table layouts, storage and device reset

**Files:**
- Create in `Noxy.NET.MediaPlayer.Presentation/Features/TableLayout/`: `FeatureTableLayoutState.cs`, `ActionTableLayoutChanged.cs`, `ActionTableLayoutRestored.cs`, `ActionTableLayoutReset.cs`, `FeatureTableLayoutReducers.cs`, `FeatureTableLayoutEffects.cs`
- Create: `Noxy.NET.MediaPlayer.Presentation/Extensions/FeatureTableLayoutStateExtension.cs`
- Modify: `Noxy.NET.MediaPlayer.Presentation/Services/DeviceResetService.cs:16-22`
- Test: `.../MediaPlayer/Presentation/FeatureTableLayoutTest.cs`; extend `.../MediaPlayer/Presentation/DeviceResetServiceTest.cs`

**Interfaces:**
- Consumes: Task 1's `TableLayout`, `TableKindEnum`, `TableLayoutSerializer`, `PresentationConstants.TableLayoutKeyPrefix`; `ActionShellStarted` (`Features/Shell`).
- Produces:
  - `[FeatureState] public record FeatureTableLayoutState { public IReadOnlyDictionary<TableKindEnum, TableLayout> LayoutMap { get; init; } = new Dictionary<TableKindEnum, TableLayout>(); }`
  - `FeatureTableLayoutState.LayoutOf(TableKindEnum kind): TableLayout` (extension; `TableLayout.Default` when the map has none).
  - `record ActionTableLayoutChanged(TableKindEnum Table, TableLayout Layout)` (user change: reduced and stored), `record ActionTableLayoutRestored(TableKindEnum Table, TableLayout Layout)` (reduced, not stored), `record ActionTableLayoutReset(TableKindEnum Table)` (reduced to default; the key is removed).
  - `FeatureTableLayoutEffects(IDevicePreferenceStorage storageDevicePreference, ILogger<FeatureTableLayoutEffects> logger)` with `[EffectMethod] Task Store(ActionTableLayoutChanged, IDispatcher)`, `Task Remove(ActionTableLayoutReset, IDispatcher)`, `Task Restore(ActionShellStarted, IDispatcher)` (reads each `TableKindEnum`, dispatches `ActionTableLayoutRestored` only for a key that parses).
  - Reducers: `ReduceChanged`, `ReduceRestored`, `ReduceReset` as `public static` methods, as `FeatureShellReducers`.

- [ ] **Step 1: Write the failing tests** (pattern of `FeatureShellEffectsTest`, using `FakeDevicePreferenceStorage`, `FakeDispatcher`, `FakeLogger<>`):
  - `Changed_IsStored_AndRestoredOnStart`: store a layout with Year shown for `Library`; `Restore(new ActionShellStarted(), _dispatcher)` dispatches one `ActionTableLayoutRestored` for `Library` whose `Layout.ColumnList()` contains Year.
  - `AMissingOrUnreadableStoredValue_DispatchesNothing` (missing key, and `"not json"`).
  - `ARestoreThatFails_IsLoggedByTypeOnly_AndDispatchesNothing` (`_storage.Failure = new InvalidOperationException("secret detail")`; warning contains the type name, never "secret").
  - `AStoreThatFails_DoesNotThrow_AndIsLoggedByTypeOnly`.
  - `Reset_RemovesTheStoredKey`.
  - `Reducers_KeepTablesIndependent`: change `Library`, then `LayoutOf(Playlist)` is still `TableLayout.Default`.
  - `Reset_ReducesToTheDefault`.
  - In `DeviceResetServiceTest`: `ResetPreferences_RemovesEveryTableLayoutKey_AndRestoresTheDefaults`: after it, no key starting with `tableLayout.` remains in the fake storage, and one `ActionTableLayoutRestored` per `TableKindEnum` with `TableLayout.Default` was dispatched.
- [ ] **Step 2: Run** `--filter FeatureTableLayoutTest` and `--filter DeviceResetServiceTest`. Expected: FAIL (types missing / assertions fail).
- [ ] **Step 3: Implement** the types above. State type and actions may share files only as `Features/Shell/` does (one record per file). `DeviceResetService.ResetPreferences` also removes `TableLayoutKeyPrefix + kind` for every `TableKindEnum` and dispatches `ActionTableLayoutRestored(kind, TableLayout.Default)`.
- [ ] **Step 4: Run** both filters. Expected: PASS.
- [ ] **Step 5: Stage** the new files.

---

### Task 3: Name lookup and duration text

**Files:**
- Create: `Noxy.NET.MediaPlayer.Presentation/Extensions/MediaFileNameExtension.cs`
- Create: `Noxy.NET.MediaPlayer.Presentation/Extensions/DurationExtension.cs`
- Modify: `Noxy.NET.MediaPlayer.Presentation/Extensions/FeatureMetadataListStateExtension.cs` (add one member)
- Test: `.../MediaPlayer/Presentation/MediaFileNameTest.cs`, `.../MediaPlayer/Presentation/DurationTextTest.cs`

**Interfaces:**
- Produces:
  - `FeatureMetadataListState.ItemMapOf(MetadataKindEnum kind): Dictionary<Guid, MetadataItem>` (extension next to `ItemListOf`; same switch, keyed by ID).
  - `IReadOnlyList<Guid>.ToItemList(IReadOnlyDictionary<Guid, MetadataItem> itemMap): List<MetadataItem>`: the items in the order of the IDs; an ID that is not in the map is left out.
  - `TimeSpan?.ToDurationText(): string`: `m:ss` under one hour, `h:mm:ss` from one hour, empty text for null. (Hours are not wrapped at 24: 25 hours is `25:00:00`.)

- [ ] **Step 1: Write the failing tests:**
  - `ToItemList_KeepsTheOrderOfTheIDs` (IDs `[b, a]` → names `["B","A"]`), `ToItemList_LeavesOutAnIDThatIsNotInTheMap`, `ToItemList_OfNoIDs_IsEmpty`.
  - `ItemMapOf_Artist_ByID` (state with two `ResponseArtist`; the map has both keyed by ID with their names).
  - Duration `[Theory]`: `0:00:00`→`"0:00"`, `0:00:07`→`"0:07"`, `0:03:05`→`"3:05"`, `0:59:59`→`"59:59"`, `1:02:03`→`"1:02:03"`, `25:00:00`→`"25:00:00"`, `null`→`""`.
- [ ] **Step 2: Run** `--filter MediaFileNameTest` and `--filter DurationTextTest`. Expected: FAIL.
- [ ] **Step 3: Implement** the three members.
- [ ] **Step 4: Run** both filters. Expected: PASS.
- [ ] **Step 5: Stage** the new files.

---

### Task 4: `MediaFileTable` renders the layout, with a Duration column and the header menu

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/MediaFileTable.razor` (the `@code` columns block at lines 191-216, the header and row `@switch`es, the tool markup), `MediaFileTable.razor.css:18-22`
- Modify: `Noxy.NET.MediaPlayer.App/Pages/Library.razor:15`, `Pages/Playlist.razor:28` (pass `Kind`)
- Modify: `Noxy.NET.MediaPlayer.App/wwwroot/css/variables.css:81` (remove `--table-columns-library`)
- Modify: `Resources/AppTexts.resx` and `AppTexts.Designer.cs`: `LibraryColumnDuration` ("Duration"), `TableColumnsReset` ("Reset columns"), `TableColumnsMenu` (aria label of the header menu, "Columns")

**Interfaces:**
- Consumes: Task 1 (`TableLayout`, `TableColumnInfo`, `ToGridTemplate`, `ColumnList`), Task 2 (`FeatureTableLayoutState.LayoutOf`, the actions), Task 3 (`ToDurationText`).
- Produces: `MediaFileTable` parameter `[Parameter] public TableKindEnum? Kind { get; set; }`. With a `Kind` the table takes its columns and grid from that table's layout in state; without one it behaves as today with `ColumnList` (Organise). The `DefaultColumnList` and the `ColumnList is null` default path are deleted. A `ColumnList` of null together with a null `Kind` throws `InvalidOperationException`.
- The right-click on the header row opens a `ContextMenu` (existing, `Noxy.NET.UI`) at the pointer with one `ContextMenuItem.Item` per hideable column: text is the column's name, `icon: "check"` when shown (else null), `closesMenu: false`, `run` dispatches `ActionTableLayoutChanged(kind, layout.WithShown(column, !shown))`; then `ContextMenuItem.Separator()` and `ContextMenuItem.Item(AppTexts.TableColumnsReset, run: dispatch ActionTableLayoutReset(kind))`. Only when `Kind` is set. The menu items are rebuilt from the layout each time it changes, so the check marks follow the state.

- [ ] **Step 1: Add** the `Kind` parameter; inject `IState<FeatureTableLayoutState>` and `IDispatcher`; make `ColumnCurrentList` and `GridStyle` come from `Layout` when `Kind` is set (`style="grid-template-columns: {layout.ToGridTemplate()}"`).
- [ ] **Step 2: Add the `Duration` case** to the header switch (sortable only if `LibrarySortEnum` already has a duration value; if not, a plain `TableCell` with `<strong>@AppTexts.LibraryColumnDuration</strong>`) and to the row switch (`<TableCell class="cell">@entry.Row.MediaFile.Duration.ToDurationText()</TableCell>`). `TrackOf` is only for the `ColumnList` path: give `Duration` the `var(--table-track-year)` track there.
- [ ] **Step 3: Add the header context menu** as described under Interfaces: `@oncontextmenu` with `preventDefault` on `.header-row`, calling `OpenAtAsync(args)`.
- [ ] **Step 4: Pass `Kind="TableKindEnum.Library"`** in `Library.razor` and `Kind="TableKindEnum.Playlist"` in `Playlist.razor`; delete `grid-template-columns: var(--table-columns-library)` from the stylesheet and the variable from `variables.css`. Cell classes: text cells keep `.cell.text`; Duration is a plain cell.
- [ ] **Step 5: Build and check by hand.** Run `dotnet build`; start the app (`run` skill if needed). Expected: the Library shows Select, State, Title, Artist, Album, Genre, Duration; right-click on the header lists the seven hideable columns (State, Artist, Album, Genre, Duration, Year, Added) with check marks; ticking Year adds it and unticking Genre removes it; the choice survives a restart; Reset restores the defaults. Playlist keeps its own choice. Organise is unchanged.
- [ ] **Step 6: Stage** changed and new files.

---

### Task 5: Resizable columns

**Files:**
- Create: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/MediaFileTable.razor.js`
- Modify: `MediaFileTable.razor`, `MediaFileTable.razor.css`
- Modify: `AppTexts.resx` / `AppTexts.Designer.cs`: `TableColumnResize` (aria label of a handle, "Resize the {0} column")

**Interfaces:**
- Consumes: Task 1's `TableColumnInfo.IsResizable/MinWidth/MaxWidth`, `TableLayout.WidthOf/WithWidth`; Task 2's `ActionTableLayoutChanged`; Task 4's `Kind`.
- Produces: JS module `MediaFileTable.razor.js`, loaded like `ContextMenu.razor.js` (`JS.GetComponentPath(typeof(MediaFileTable))`), exporting `Attach(table, reference)` and `Detach(table)`. In the header, every resizable column's cell has a `<span class="resize" data-column="Artist" data-min="96" data-max="800" role="separator" aria-orientation="vertical" aria-label=...>` on its right edge. `Attach` listens (delegated, on the table element) for `pointerdown` on `.resize`: it captures the pointer; on `pointermove` it sets `--column-width-<column>` on the table element to `startWidth + dx` px clamped to `data-min` and `data-max` (live drag, no .NET call); on `pointerup` it calls `[JSInvokable] Task ColumnResized(string column, int widthPixel)` on the component, then removes the custom property. `ColumnResized` dispatches `ActionTableLayoutChanged(kind, layout.WithWidth(parsedColumn, widthPixel))` and calls `StateHasChanged`. Escape during a drag cancels it (property removed, no call).
- The handle sits on the header cell's edge, is `position: absolute` inside a `position: relative` header cell, 8px wide (CSS only, use existing size variables), `cursor: col-resize`, `touch-action: none`, and does not trigger the sort button underneath (stop propagation of the click).

- [ ] **Step 1: Write `MediaFileTable.razor.js`** with `Attach`/`Detach` as above; start width is the header cell's `getBoundingClientRect().width`.
- [ ] **Step 2: Load the module** in `OnAfterRenderAsync(firstRender)` when `Kind` is set, create a `DotNetObjectReference`, call `Attach` on the table element (`ElementReference`), and dispose both in `DisposeAsync` (the table implements `IAsyncDisposable`; follow `Popover.razor` for the disposed flags and the `JSDisconnectedException` handling).
- [ ] **Step 3: Render the `.resize` handle** in the header cells of resizable columns and style it.
- [ ] **Step 4: Build and check by hand.** Expected: dragging the Artist edge resizes only Artist while the pointer moves; releasing keeps the width; restarting the app keeps it; Title takes the rest; a window resize changes only Title; scrolling a long Library moves no column; dragging below the minimum stops at the minimum; Reset restores the default widths; a drag released outside the window still ends; the sort click still works.
- [ ] **Step 5: Stage** changed and new files.

---

### Task 6: Artist and genre cells with the overflow popover

**Files:**
- Create: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/NameListCell.razor` (+ `.razor.css`, `.razor.js`)
- Modify: `MediaFileTable.razor` (Artist and Genre cases)
- Modify: `AppTexts.resx` / `AppTexts.Designer.cs`: `TableShowAllNames` (aria label and title of the "…" button, "Show all")

**Interfaces:**
- Consumes: Task 3's `ItemMapOf`, `ToItemList`; `Popover` (`Noxy.NET.UI`) with `Anchor`, `Side`, `Align`, `Open`, `OpenChanged`.
- Produces: `NameListCell` with `[Parameter, EditorRequired] public required IReadOnlyList<MetadataItem> ItemList { get; set; }`. It shows the names joined by `", "` in one line, cut with an ellipsis (as the existing `.cell.text`). When the text is cut, a `<button type="button" class="more" aria-haspopup="true">` with a `more_horiz` `MaterialIcon` appears at the end of the cell; it opens a `Popover` anchored to it that lists every name on its own line (a plain `<ul>`; not clickable until the pages project; a click on the button must not select, play or drag the row: `@onclick:stopPropagation`).
- The JS module `NameListCell.razor.js` exports `Watch(element, reference)` / `Unwatch(element)`: a `ResizeObserver` on the text element that calls `[JSInvokable] Task OverflowChanged(bool overflows)` when `scrollWidth > clientWidth` changes. The component re-renders only when the value changed. Nothing is observed for a cell with fewer than two names; one name that is cut still shows the ellipsis but no button (a single long name has nothing more to list).
- In `MediaFileTable`: `StateMetadataList` (`IState<FeatureMetadataListState>`) is injected; the two maps (`ItemMapOf(Artist)`, `ItemMapOf(Genre)`) are rebuilt only when the state instance changes (the same cache shape as `PlayingSet`); the Artist cell renders `<NameListCell ItemList="entry.Row.MediaFile.ArtistIDList.ToItemList(_artistMap)"/>` and the Genre cell the same with `GenreIDList` and the genre map. The list is built once per row render, not per cell element. The Album cell keeps `@entry.Row.MediaFile.Album`.

- [ ] **Step 1: Create `NameListCell`** with its stylesheet and module, disposing the observer and the `DotNetObjectReference` like `Popover.razor`.
- [ ] **Step 2: Use it** for Artist and Genre in `MediaFileTable` (including the cache of the two maps).
- [ ] **Step 3: Build and check by hand.** Expected: a song with several artists in a narrow Artist column shows an ellipsis and the "…" button; clicking it lists every artist; widening the column until it fits removes the button; a row with one artist never shows the button; clicking the button does not tick, play or start a drag; with an artist renamed in Organise the table shows the new name without a reload; a song whose artist ID is not in the list shows an empty cell.
- [ ] **Step 4: Stage** the new and changed files.

---

### Task 7: Clean-up and full verification

**Files:**
- Modify: `docs/specs/mediaplayer/2026-11-29-table-columns-design.md` only if the built result differs from it

- [ ] **Step 1: Run the whole unit-test project**: `dotnet test Noxy.NET.Test/Noxy.NET.Test.UnitTest`. Expected: all PASS.
- [ ] **Step 2: Run `dotnet build`** of the whole solution. Expected: no errors and no new warnings.
- [ ] **Step 3: Search for leftovers**: `Grep` for `table-columns-library`, `DefaultColumnList` and `ColumnList is null`; expected: no matches.
- [ ] **Step 4: Run the manual checklist** of Tasks 4, 5 and 6 once more on Library and Playlist; also check that Organise and the Queue look and behave as before.
- [ ] **Step 5: Stage** any remaining changed files; report what was checked by hand and anything that could not be checked.
