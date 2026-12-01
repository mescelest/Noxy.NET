# Global Search Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A hotkey-opened search box over songs, artists, albums and playlists, a session-only Search page that keeps chosen searches as tabs, and a user-settable search hotkey.

**Architecture:** One `SearchService` (Presentation) reads the library, metadata and playlist Fluxor state and returns grouped, ranked results. The box (App) and the Search page (App) both call it. Tabs live in a new `FeatureSearchState` (never persisted). The hotkey is a text setting (`SearchHotkey`) parsed into a `KeyCombo`; a new `SearchHotkeyWatcher` JS module listens for it.

**Tech Stack:** C# / .NET 10, MAUI Blazor Hybrid, Fluxor, xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-12-01-global-search-design.md`

## Global Constraints

- Search reads state only; no server call. Lyrics are not searched.
- Debounce delay is the user setting `SearchDelayMilliseconds`, default **300**, range 0 to 2000.
- Default search hotkey **Ctrl+K**, stored as the text setting `SearchHotkey` with default `Ctrl+KeyK` (modifiers `Ctrl`, `Alt`, `Shift`, `Meta` in that order, then `KeyboardEvent.code`, joined by `+`).
- A custom hotkey needs at least one modifier and may not equal a binding in `HotkeyCatalog`.
- Box shows at most **5** results per group; the page shows all. A blank query returns nothing.
- Search tabs are kept for the session only (not stored anywhere).
- UI text says "song". Texts go in `AppTexts` (App) or `PresentationTexts`, no magic strings, one class per file, interfaces in `Interfaces`, enum names end in `Enum`.
- Never commit. `git add` each new file. Docs in `docs/specs/<project>/`.
- Unit tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*SomeTest"` (no `dotnet test`). Razor, JS and CSS can only be compile-checked: build the App into a scratch folder (see memory note `reference_running-tests-and-app-build`), and list what the user checks by hand.

## Review Focus

- A query of only spaces or with regex characters (`(`, `[`, `\`) returns nothing or plain matches and never throws. (Task 1)
- An accented name (`Beyoncé`) is found by `beyonce`, and `é` typed finds it too. (Task 1)
- A song with no artist, album or title match in the box still lets Enter do nothing harmful (empty results: Enter is ignored). (Task 5)
- An artist or album with no songs left: Shift+Enter shows a toast and does not throw. (Task 4)
- The hotkey setting holds garbage text (`"???"`): the watcher falls back to the default and does not throw. (Tasks 3, 6)
- Closing the last search tab and reopening the page works; closing a tab selects a neighbour. (Task 7)

---

### Task 1: SearchQuery and SearchService

**Files:**
- Create: `Noxy.NET.MediaPlayer.Presentation/Models/SearchQuery.cs`, `SearchItem.cs`, `SearchResult.cs`
- Create: `Noxy.NET.MediaPlayer.Presentation/Enums/SearchItemKindEnum.cs` (`Song`, `Artist`, `Album`, `Playlist`)
- Create: `Noxy.NET.MediaPlayer.Presentation/Interfaces/Services/ISearchService.cs`, `Services/SearchService.cs`
- Modify: `Noxy.NET.MediaPlayer.Presentation/ServiceCollectionExtensions.cs` (register singleton, next to `IHotkeyService`)
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fakes/FakeState.cs` (`FakeState<T> : IState<T>`, settable `Value`)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/SearchQueryTest.cs`, `SearchServiceTest.cs`

**Interfaces:**
- Produces:
  - `public sealed record SearchQuery` with `static SearchQuery Parse(string? text)`, `bool IsBlank`, `int? Rank(string name, string? detail)`: 0 when the folded name starts with the folded query, 1 when every word is contained in the name, 2 when every word is contained in name + detail, otherwise null. Folding = case-insensitive and accent-insensitive (`Normalize(FormD)` with marks removed). Plain `string` comparison, no regex.
  - `public sealed record SearchItem(SearchItemKindEnum Kind, Guid ID, string Name, string? Detail)`; `Detail` is the artist for a song, the artist names for an album, the entry count text is not needed (null) for artist and playlist.
  - `public sealed record SearchResult(List<SearchItem> SongList, List<SearchItem> ArtistList, List<SearchItem> AlbumList, List<SearchItem> PlaylistList)` with `static SearchResult Empty`, `bool IsEmpty`, `List<SearchItem> All` (songs, artists, albums, playlists, in that order).
  - `interface ISearchService { SearchResult Search(string? query, int? limitPerGroup); }`
  - `SearchService(IState<FeatureLibraryState>, IState<FeatureMetadataListState>, IState<FeaturePlaylistListState>)`. Songs match on title (name) and artist (detail); artists on `Name`; albums on `Title` with the artist names (looked up in `ArtistList` by `ArtistIDList`) as detail; playlists on `Name`. Within a group sort by rank, then by name (ordinal, ignore case); then apply the limit.

- [ ] **Step 1: Write the failing tests.** `SearchQueryTest`: `Rank_NameStartsWithQuery_IsZero` ("moon" vs "Moonlight Sonata" → 0), `Rank_NameContainsAllWords_IsOne` ("sonata moon" vs "Moonlight Sonata" → 1), `Rank_WordInDetail_IsTwo` ("moon sinatra" vs "Blue Moon", "Sinatra" → 2), `Rank_NoMatch_IsNull`, `Rank_IgnoresCaseAndAccents` ("beyonce" vs "Beyoncé" → 0, and "BEYONCÉ" vs "beyonce" → 0), `Parse_BlankOrSpaces_IsBlank`, `Rank_RegexCharacters_AreLiteral` ("(" vs "a (live)" → 1, no throw). `SearchServiceTest`: `Search_Blank_ReturnsEmpty`, `Search_GroupsEachKind` (one song, artist, album, playlist containing "moon"), `Search_StartsWithRanksAboveContains` (songs "Blue Moon" and "Moonlight": Moonlight first), `Search_Limit_CutsEachGroup` (limit 2 with 3 matching songs → 2), `Search_NoLimit_ReturnsAll`, `Search_AlbumDetail_IsArtistNames`.
- [ ] **Step 2: Run** `-class "*SearchQueryTest"` and `-class "*SearchServiceTest"`. Expected: compile failure (types missing).
- [ ] **Step 3: Implement** the types above in the listed files, matching the signatures.
- [ ] **Step 4: Run** both classes. Expected: all pass.
- [ ] **Step 5:** `git add` the new files (no commit).

### Task 2: Search delay setting

**Files:**
- Modify: `Noxy.NET.MediaPlayer.Domain/Declarations/SettingKey.cs` (add `SearchDelayMilliseconds`, `SearchHotkey`), `SettingCatalog.cs` (declare both, add to `DeclarationList`)
- Modify: `Noxy.NET.MediaPlayer.Presentation/Interfaces/Services/ISettingService.cs`, `Services/SettingService.cs`
- Modify: the settings page that lists the cards (find where `SectionSettings` gets its `KeyList`) to show both keys; texts for label/help in `AppTexts` (find how `LabelOf`/`HelpOf` in `SettingList.razor` map keys and follow it)
- Test: the existing setting-catalog and setting-service tests (find with `Grep SettingCatalog` in `Noxy.NET.Test`)

**Interfaces:**
- Produces: `SettingCatalog.SearchDelayMilliseconds = new SettingDeclarationInteger(SettingKey.SearchDelayMilliseconds, 300, 0, 2000)`; `SettingCatalog.SearchHotkey = new SettingDeclarationText(SettingKey.SearchHotkey, HotkeyCatalog.SearchDefault, 40)` is not possible from Domain (HotkeyCatalog is in Presentation), so the default is the literal `"Ctrl+KeyK"` held in a `SettingCatalog.SearchHotkeyDefault` constant that `HotkeyCatalog.SearchDefault` (Task 3) references. `ISettingService`: `Task<int> GetSearchDelayMilliseconds()` and `Task<string> GetSearchHotkey()`, written like `GetPrefetchCount` (a stored value of the wrong kind or out of range counts as the default; a blank or over-long text counts as the default).

- [ ] **Step 1: Write failing tests:** `SettingCatalog_SearchDelay_DefaultIs300InRange0To2000`; `SettingService_GetSearchDelayMilliseconds_NoStoredValue_Returns300`; `..._OutOfRange_Returns300`; `GetSearchHotkey_NoStoredValue_ReturnsCtrlKeyK`; `GetSearchHotkey_Blank_ReturnsCtrlKeyK`. Follow the pattern of the existing `GetPrefetchCount` tests.
- [ ] **Step 2: Run** those test classes; expect failure.
- [ ] **Step 3: Implement** keys, declarations, service methods, settings page entry and texts.
- [ ] **Step 4: Run** the same classes plus any test that counts declarations or checks the fingerprint; fix expectations that legitimately change. Expect pass.
- [ ] **Step 5:** `git add` new files.

### Task 3: KeyCombo and the Search hotkey binding

**Files:**
- Create: `Noxy.NET.MediaPlayer.Presentation/Models/KeyCombo.cs`
- Modify: `Enums/HotkeyActionEnum.cs` (add `Search`), `Declarations/HotkeyCatalog.cs` (add `SearchDefault` = `SettingCatalog.SearchHotkeyDefault`, `FindClash(KeyCombo)`), `Services/HotkeyService.cs` (the `Search` action is not handled here; leave it out of the switch's actions and document that the box opens it, see Task 6)
- Test: `.../Presentation/KeyComboTest.cs`, `HotkeyCatalogTest.cs` (extend if it exists)

**Interfaces:**
- Produces: `public sealed record KeyCombo(bool Ctrl, bool Alt, bool Shift, bool Meta, string Code)` with `static KeyCombo? Parse(string? text)` (null for blank, unknown modifier, wrong order, missing or empty code), `override string ToString()` (canonical: `Ctrl+Alt+Shift+Meta+<Code>`, only the set modifiers), `bool HasModifier`, `string Display` (modifiers then the code with a leading `Key` or `Digit` removed, so `Ctrl+KeyK` shows `Ctrl+K`). `HotkeyCatalog.FindClash(KeyCombo combo)` returns the `Hotkey` whose `Key` equals the combo's `ToString()`, or null.

- [ ] **Step 1: Failing tests:** `Parse_CtrlKeyK_SetsCtrlAndCode`; `Parse_Garbage_IsNull` ("???", "", null, "Ctrl+", "Shift+Ctrl+KeyK" wrong order); `ToString_RoundTrips`; `HasModifier_BareKey_IsFalse`; `Display_StripsKeyPrefix` ("Ctrl+KeyK" → "Ctrl+K", "Alt+Digit1" → "Alt+1", "Ctrl+Space" → "Ctrl+Space"); `FindClash_Space_ReturnsSpaceHotkey` (`Parse("Space")`); `FindClash_CtrlKeyK_IsNull`; `HotkeyCatalog_HasNoDuplicateKeys`.
- [ ] **Step 2: Run** `-class "*KeyComboTest"` and `-class "*HotkeyCatalogTest"`; expect failure.
- [ ] **Step 3: Implement** as specified.
- [ ] **Step 4: Run** same; expect pass.
- [ ] **Step 5:** `git add` new files.

### Task 4: SearchActionService

**Files:**
- Create: `Interfaces/Services/ISearchActionService.cs`, `Services/SearchActionService.cs` (Presentation), register in `ServiceCollectionExtensions.cs`
- Create: `Noxy.NET.MediaPlayer.Presentation/Enums/SearchActionEnum.cs` (`Open`, `Play`, `Queue`)
- Test: `.../Presentation/SearchActionServiceTest.cs` (use the existing fake playback control service if one exists in `Fakes`, otherwise add `FakePlaybackControlService`)

**Interfaces:**
- Consumes: `IPlaybackControlService` (`StartLibrary`, `StartMetadata`, `StartPlaylist`, `AddToQueue`), `IState<FeatureLibraryState>`.
- Produces: `Task<bool> Perform(SearchItem item, SearchActionEnum action)` returning false when nothing could be done (an artist or album with no songs). `Open` is for navigation and returns true without calling playback (the component navigates using `MetadataKindEnum.ToRoute` for artist and album and `playlist/{id}`). `Play`: song → `StartLibrary(id, LibrarySortEnum.Title, false, "")`; artist/album → `StartMetadata(kind, id, <first song of that metadata in title order>, LibrarySortEnum.Title, false, "")`, false when it has none; playlist → `StartPlaylist(id)`. `Queue`: song → `AddToQueue(id)`; any other kind → false. Decided with the user: the song starts the Library queue as a double-click does (no single-song queue).

- [ ] **Step 1: Failing tests:** `Play_Song_StartsLibraryAtSong`; `Play_Artist_StartsMetadataAtFirstSongOfArtist`; `Play_ArtistWithNoSongs_ReturnsFalseAndStartsNothing`; `Play_Playlist_StartsPlaylist`; `Queue_Song_AddsToQueue`; `Queue_Album_ReturnsFalse`; `Open_ReturnsTrueAndPlaysNothing`.
- [ ] **Step 2:** Run `-class "*SearchActionServiceTest"`; expect failure. **Step 3:** implement. **Step 4:** run; expect pass. **Step 5:** `git add`.

### Task 5: Search feature state, the box and its hotkey

**Files:**
- Create: `Presentation/Features/Search/FeatureSearchState.cs` (`IsBoxOpen`, `TabList` as `List<SearchTab>`, `SelectedTabID`), `ActionSearchBoxOpened.cs`, `ActionSearchBoxClosed.cs`, `FeatureSearchReducers.cs`; `Models/SearchTab.cs` (`Guid ID`, `string Query`)
- Create (App): `Components/Search/SearchBox.razor` (+ `.razor.css`), `Components/Layouts/SearchHotkeyWatcher.razor` + `.razor.js`
- Modify: `Components/Layouts/MainLayout.razor` (add `<SearchBox/>` and `<SearchHotkeyWatcher/>` beside `<HotkeyWatcher/>`), `AppTexts` resx (placeholder, group titles, "Show results in page", empty text), `docs/UI-GUIDE.md` conventions followed (read it first)
- Test: `.../Presentation/FeatureSearchReducersTest.cs`

**Interfaces:**
- Produces: reducers `ReduceBoxOpened(state, ActionSearchBoxOpened)` sets `IsBoxOpen` true; `ReduceBoxClosed` false. `SearchTab`/tab actions are added in Task 7.
- `SearchHotkeyWatcher` follows `HotkeyWatcher`: loads the combo from `ISettingService.GetSearchHotkey()` (parse with `KeyCombo.Parse`; null or a combo with no modifier falls back to `HotkeyCatalog.SearchDefault`), calls the module `Watch(reference, comboParts)`, re-reads on `ISettingService.Changed`, and dispatches `ActionSearchBoxOpened` from a `[JSInvokable] Open()`. The JS handler matches `event.code` and the four modifier flags exactly, ignores repeats, works while a field is focused, does not fire when `dialog[open]` other than the box itself is open, and calls `preventDefault`.
- `SearchBox`: a centered overlay with a text field (`InputControlText`, `OnInputDelay` from `GetSearchDelayMilliseconds()`) and the groups from `ISearchService.Search(query, 5)`; first result selected on new results; up/down move across groups; Enter, Shift+Enter, Ctrl+Enter call `ISearchActionService.Perform` with `Open`/`Play`/`Queue` as the spec's key table says (song: Enter and Shift+Enter both `Play`); Alt+Enter and a last row "Show results in page" call Task 7's `ShowInPage`; Esc and clicking outside close; closing happens after Open and Play, not after Queue; `Open` navigates with `NavigationManager`; a false result from `Perform` shows a toast through `IToastService`; Enter with no results does nothing; opening while open focuses the field.

- [ ] **Step 1: Failing test:** `BoxOpened_SetsIsBoxOpen` and `BoxClosed_ClearsIt`.
- [ ] **Step 2:** run `-class "*FeatureSearchReducersTest"`; expect failure. **Step 3:** implement state, actions, reducers. **Step 4:** run; expect pass.
- [ ] **Step 5:** Implement the watcher, the box and the layout wiring and texts; build the App into a scratch folder; expect 0 errors.
- [ ] **Step 6:** `git add` new files. Report what the user must check by hand (spec's by-hand list, first bullet).

### Task 6: Handoff check for part 1

- [ ] Run the whole unit test suite (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`); expect all pass. Stop and show the user part 1 before part 2.

### Task 7: Search tabs and the Search page

**Files:**
- Modify: `Features/Search/FeatureSearchReducers.cs`; create `ActionSearchTabAdded.cs` (carries the query), `ActionSearchTabClosed.cs` (`Guid`), `ActionSearchTabSelected.cs` (`Guid`), `ActionSearchTabQueryChanged.cs` (`Guid`, `string`)
- Create (App): `Pages/Search.razor` (`@page "/search"`), `Components/Search/SearchResultView.razor` (+ css) showing a tab's results
- Modify (App): `Components/Scaffolding/SidebarElement.razor` (a "Search" link, icon `search`, after Library), `SearchBox.razor` (`ShowInPage` dispatches `ActionSearchTabAdded`, closes the box, navigates to `search`), texts
- Test: extend `FeatureSearchReducersTest`

**Interfaces:**
- Produces reducers: `ReduceTabAdded` appends `new SearchTab(Guid.NewGuid(), query)` and selects it; `ReduceTabClosed` removes the tab and, when it was selected, selects the neighbour (the next, else the previous, else none); `ReduceTabSelected`; `ReduceTabQueryChanged` changes that tab's query.
- `Search.razor`: tab strip with a close button per tab and a "+" (adds an empty tab), a query field per selected tab (same debounce), and `SearchResultView`, which calls `ISearchService.Search(query, null)`. Songs use `MediaFileTable` with `Kind="TableKindEnum.MediaFiles"` like `Library.razor` (selection, row menu, sort, play via `StartLibrary`); artists, albums and playlists reuse whatever card or list the Artist/Album/Playlist list pages already show (find them first); an empty state with `EmptyState` when there are no tabs or results. State is the Fluxor feature, so leaving and returning keeps tabs.

- [ ] **Step 1: Failing tests:** `TabAdded_AppendsAndSelects`; `TabClosed_Selected_SelectsNextThenPrevious`; `TabClosed_LastTab_LeavesNoSelection`; `TabClosed_NotSelected_KeepsSelection`; `TabQueryChanged_ChangesOnlyThatTab`; `TabSelected_UnknownID_IsIgnored`.
- [ ] **Step 2:** run the class; expect failure. **Step 3:** implement reducers and actions. **Step 4:** run; expect pass.
- [ ] **Step 5:** Implement the page, the sidebar link and `ShowInPage`; build the App; expect 0 errors. **Step 6:** `git add`; report the by-hand checks (tabs survive navigation; a restart clears them).

### Task 7b: Context menus on results

**Files:**
- Create (App): `Components/ContextMenus/MetadataContextMenu.razor` (+ `.razor.css` only if needed): the menu for an artist or an album: Open, Play, Edit (opens `MetadataItemDialog` with `Kind` and `ItemID`). Parameters: the `SearchItem`, `OnOpen`/`OnPlay` callbacks (the host navigates and plays through `ISearchActionService`).
- Modify (App): `SearchBox.razor` (right-click, Menu key and Shift+F10 on the selected result open the menu for it; Esc closes the menu before the box), `SearchResultView.razor` (right-click and a `RowMenuButton` on rows; songs via `LibraryContextMenu` with `SelectedSet` holding just that song, `SelectedKeyList` the same; playlists via `PlaylistContextMenu`; artists and albums via `MetadataContextMenu`), texts in `AppTexts`.

**Interfaces:**
- Consumes: `LibraryContextMenu.OpenAtAsync(MouseEventArgs, Guid)`; `PlaylistContextMenu` (find its open method and `Place` constants first and add a place for the search); `MetadataItemDialog` parameters `Kind`, `ItemID`.
- Produces: `MetadataContextMenu.OpenAtAsync(MouseEventArgs args)`.

- [ ] **Step 1:** Read `LibraryContextMenu`, `PlaylistContextMenu` and `OrganiseContextMenu` for the menu pattern; implement `MetadataContextMenu` the same way.
- [ ] **Step 2:** Wire the menus into the box and the page as listed; a song's menu acts on that song alone, even when other rows are ticked on the page.
- [ ] **Step 3:** Build the App into a scratch folder; expect 0 errors. `git add` new files. By hand: right-click and the keyboard route on each kind in the box; the "⋯" button and right-click on the page; Esc order; the menu items work (add to queue, edit, add to playlist).

### Task 8: Shared hotkey input control

**Files:**
- Create: `docs/specs/shared/2026-12-01-hotkey-input-design.md` (short spec: intent, goals, non-goals, the contract below)
- Create: `Noxy.NET.UI/Noxy.NET.UI.Shared/Components/InputControls/InputControlHotkey.razor`, `.razor.css`, `.razor.js` (follow `InputControlText` for the base class, `class`/attributes handling and error display)

**Interfaces:**
- Produces: parameters `string? Value`, `EventCallback<string?> ValueChanged`, `string? Error`, `string? Placeholder`. Shows `Value` as text. A click starts recording (visible state, `aria-live`); the next key combination (keydown with a non-modifier key) is raised as the string `Ctrl+Alt+Shift+Meta+<event.code>` (only set modifiers, that order); Escape cancels; blur cancels. It validates nothing.

- [ ] **Step 1:** Write the spec file. **Step 2:** Implement the control. **Step 3:** build the UI.Shared project and the App; expect 0 errors. **Step 4:** `git add` new files; by-hand check: click, press Ctrl+Shift+F, Esc, blur.

### Task 9: Hotkey setting in Settings

**Files:**
- Modify (App): `Components/Settings/SettingList.razor` (for key `SettingKey.SearchHotkey` render `InputControlHotkey` and a "reset to default" button instead of `InputControlText`), the settings page `KeyList`, texts
- Test: a pure rule class in Presentation: `Models/SearchHotkeyRule.cs` with `static string? Check(string? text)` returning a refusal message or null; test in `.../Presentation/SearchHotkeyRuleTest.cs`

**Interfaces:**
- Produces: `SearchHotkeyRule.Check(text)`: null when `KeyCombo.Parse(text)` is valid, has a modifier and `HotkeyCatalog.FindClash` is null; otherwise a message from `PresentationTexts` (`SearchHotkeyNeedsModifier`, `SearchHotkeyClash` formatted with the clashing key, `SearchHotkeyInvalid`).
- `SettingList` calls `Check` before `Save`; a message goes into `_errorMap` like a refused write. Reset saves `SettingCatalog.SearchHotkeyDefault`.

- [ ] **Step 1: Failing tests:** `Check_CtrlKeyK_IsNull`; `Check_BareKeyK_NeedsModifier`; `Check_Garbage_IsInvalid`; `Check_Space_ReportsClash` (use a catalog-equal combo with the modifier requirement bypassed through `FindClash`; if unreachable, test `FindClash` only and keep `Check`'s clash branch for future bindings).
- [ ] **Step 2:** run `-class "*SearchHotkeyRuleTest"`; expect failure. **Step 3:** implement rule and `SettingList` change. **Step 4:** run; expect pass; build the App; expect 0 errors.
- [ ] **Step 5:** `git add`; by-hand check: change the hotkey, press the new one at once (no restart); reset returns Ctrl+K; a refused combo shows its message.

### Task 10: Final verification

- [ ] Run the full unit test suite; expect all pass. Build the App into a scratch folder; expect 0 errors.
- [ ] Walk the spec's "By hand" list and give the user the checklist of what remains for them to run.
- [ ] Leave the plan file in place (committed until the work is done, per `CLAUDE.md`); do not commit anything.

## Self-review notes

- Spec coverage: service and ranking (T1), debounce setting (T2), hotkey and binding rules (T3, T9), play/open/queue (T4), box and hotkey watcher (T5), page, tabs, show-in-page (T7), shared control with its own spec (T8). Debounce "cancel an older query" is moot: search is synchronous, so `OnInputDelay` of the existing text control is enough *(my call)*.
- Not covered by an automated test (Razor, JS, CSS): the box, the page, the watcher and the control; each has a by-hand line.
