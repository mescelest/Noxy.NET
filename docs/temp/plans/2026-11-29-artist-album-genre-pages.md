# Artist, Album and Genre Pages Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add artist, album and genre pages, linked from every artist, album and genre name in the Library, Playlist and Queue tables, and give the Queue its own resizable column layout while Library and Playlist share one.

**Architecture:** The three pages are thin routes over one `MetadataFilePage` component that filters the client-side Library state and renders the shared `MediaFileTable`, which gains optional section headings for the album's discs. Playback uses new query-based queue sources (`Artist`, `Album`, `Genre`) driven by a new `PlayMetadata` player command. Column layouts are keyed by `TableKindEnum` (`MediaFiles`, `Queue`).

**Tech Stack:** .NET 10, Blazor (MAUI hybrid), Fluxor, xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-11-29-artist-album-genre-pages-design.md`

## Global Constraints

- Do not commit. New files are added with `git add`. (project memory: no commits)
- Pre-production: no fallbacks, no backfill, no migration of saved column layouts. Old `Library` and `Playlist` layout keys are simply dropped.
- One class per file (Fluxor state may share). Floats are compared with a tolerance, never `==`.
- Do not add CSS variables without asking the user first; reuse existing ones.
- Reuse the app's existing controls and row sizes; rows and headings are a fixed 48px (`ItemSize="48"` in `MediaFileTable`, `--size-library-row` in `QueueList`).
- UI text for songs says "song" (mediaplayer wording); strings go in `Noxy.NET.MediaPlayer.App/Resources/AppTexts.resx` and `AppTexts.Designer.cs`.
- Section names: disc headings "Disc N" (only when the album has more than one disc), last section "Other tracks".
- Library, Playlist and Organise behaviour must not change (Organise uses `FixedLayout`, not a `Kind`).
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*SomeTest"` (no filter runs all). Compile-check the App with `dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.App/Noxy.NET.MediaPlayer.App.csproj -f net10.0-windows10.0.19041.0 -p:OutDir=<scratchpad>/appout/`. There is no way to drive the GUI: Razor, CSS and JS are compile-checked only, and Task 9 lists what the user checks by hand.

## Review Focus

- An album whose songs have no track numbers at all: one "Other tracks" section, ordered by title (Task 1).
- A song with a disc number but no track number: goes to "Other tracks", not to its disc (Task 1).
- A song with a track number but no disc number: goes to Disc 1 (Task 1).
- Two songs with the same track number, or the same title: order is stable (title, then ID) so the page and the queue agree (Task 1, 2).
- An artist, album or genre deleted or merged while its page is open or playing: the page says it is gone; the queue source part empties instead of throwing (Task 2, 8).
- A song with several artists or genres is on each of their pages, and a name link on it goes to the one that was clicked (Task 6, 8).
- Search that matches nothing on an album page: no headings are left behind (Task 5, 8).

---

### Task 1: Album sections

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Enums/AlbumSectionKindEnum.cs`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Models/AlbumSection.cs`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Extensions/AlbumSectionExtension.cs`
- Modify: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fixtures/MediaFileFactory.cs` (add `int? trackNumber = null, int? discNumber = null` and set `TrackNumber`, `DiscNumber`)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/AlbumSectionTest.cs`

**Interfaces:**
- Produces:
  - `enum AlbumSectionKindEnum { Disc, Other }`
  - `sealed record AlbumSection(AlbumSectionKindEnum Kind, int DiscNumber, IReadOnlyList<ResponseMediaFile> FileList)` (`DiscNumber` is 0 for `Other`)
  - extension on `IEnumerable<ResponseMediaFile>`: `List<AlbumSection> ToAlbumSectionList()` and on `IReadOnlyList<AlbumSection>`: `List<ResponseMediaFile> Flatten()`

- [ ] **Step 1: Write the failing tests** in `AlbumSectionTest` (namespace `Noxy.NET.Test.MediaPlayer.Presentation`), using `MediaFileFactory.Create(title, trackNumber:, discNumber:)`:
  - `OneDisc_IsOneSection_InTrackOrder`: tracks 3, 1, 2 with no disc number give one `Disc` section with `DiscNumber == 1` and titles in track order.
  - `TwoDiscs_AreTwoSections_InDiscOrder_ThenTrackOrder`: disc 2 track 1, disc 1 track 2, disc 1 track 1 give `[Disc 1: t1, t2]`, `[Disc 2: t1]`.
  - `NoTrackNumber_GoesToOther_AfterTheDiscs_ByTitleThenID`: includes a song with disc 1 and no track number; it is in `Other`, not in Disc 1; `Other` is last and sorted by title (ordinal, ignore case), equal titles by `ID`.
  - `NoTrackNumbersAtAll_IsOnlyOther`.
  - `EqualTrackNumbers_AreOrderedByTitleThenID`.
  - `Empty_GivesNoSections`.
  - `Flatten_IsTheSectionsInOrder`.
- [ ] **Step 2: Run** `-class "*AlbumSectionTest"`. Expected: build error or FAIL (types missing).
- [ ] **Step 3: Implement** the three files. Rules: a song with `TrackNumber` is in disc `DiscNumber ?? 1`; a song without `TrackNumber` is `Other`. Discs ascending, `Other` last, empty sections never returned. Inside a disc: `TrackNumber`, then title (`StringComparer.OrdinalIgnoreCase`), then `ID`. Inside `Other`: title, then `ID`.
- [ ] **Step 4: Run** `-class "*AlbumSectionTest"`. Expected: all PASS.
- [ ] **Step 5:** `git add` the new files.

### Task 2: Artist, album and genre queue sources

**Files:**
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Domain/Enums/QueueSourceKindEnum.cs` (add `Artist`, `Album`, `Genre`)
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Domain/Responses/Remote/ResponseQueueSource.cs` (add `public Guid? MetadataID { get; init; }`)
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Services/QueueSourceService.cs` (`Load`, `Key`, `IsNew`)
- Modify: every place that constructs a `ResponseQueueSource` (`required` members are unchanged, `MetadataID` is optional, so only the compile errors of the exhaustive `switch`es on the kind need fixing: grep `QueueSourceKindEnum` in `QueueService.cs`, `QueueSourceService.cs`, and anything the build reports)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/QueueSourceServiceTest.cs` (extend)

**Interfaces:**
- Consumes: `ToAlbumSectionList()`, `Flatten()` from Task 1.
- Produces: queue source kinds `Artist`, `Album`, `Genre` with `MetadataID`. They behave like `Library` for `Key` and `IsNew` (an item is its media file, ItemIDs are new on each build).

- [ ] **Step 1: Write the failing tests** in `QueueSourceServiceTest` (add a helper `Metadata(QueueSourceKindEnum kind, Guid id, LibrarySortEnum sort = Title, bool descending = false, string search = "")`):
  - `BuildBase_Artist_HasOnlyTheFilesOfThatArtist_SortedAndSearchedLikeTheLibrary`: two artists, a file with both artists is in both.
  - `BuildBase_Genre_HasOnlyTheFilesOfThatGenre`.
  - `BuildBase_Album_IsInAlbumOrder_IgnoringSort`: disc 2 before nothing, disc 1 tracks, "Other" last; `Sort = Artist, Descending = true` changes nothing.
  - `BuildBase_Album_Search_NarrowsTheFiles_KeepingAlbumOrder`.
  - `BuildBase_MetadataWithNoFiles_IsAnEmptyList_NotNull`.
  - `Build_Album_WithStartID_StartsAtThatFileInAlbumOrder_ShuffleOff`.
  - `PlaceNew_Artist_PlacesLikeTheLibrary` (a new file of the artist is placed after the nearest earlier queued item).
- [ ] **Step 2: Run** `-class "*QueueSourceServiceTest"`. Expected: FAIL.
- [ ] **Step 3: Implement** `LoadMetadata(ResponseQueueSource)` in `QueueSourceService`: take `storeMetadata.GetMediaFileList()`, ordered by `ID` first (as `LoadLibrary` does), keep files whose `ArtistIDList`/`GenreIDList` contains `MetadataID` or whose `AlbumID == MetadataID`, apply `.Filter(source.Search)`, then `.Sort(source.Sort, source.Descending)` for artist and genre, or the album order (`ToAlbumSectionList().Flatten()`) for album. A null `MetadataID` gives an empty built source. Add the three kinds to the `Library` arms of `Key` and `IsNew`.
- [ ] **Step 4: Run** `-class "*QueueSourceServiceTest"` and `-class "*QueueServiceTest"`. Expected: PASS.
- [ ] **Step 5:** Confirm in `QueueService.HandleLibraryDiff` that songs removed from the library leave a metadata-sourced queue (the removal part is kind-independent); only the addition part stays `Library`-only, as the spec says. Add a test in `QueueServiceTest`: `LibraryDiff_Removal_RemovesFromAnArtistSourcedQueue`.

### Task 3: The `PlayMetadata` command

**Files:**
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Domain/Enums/PlayerCommandEnum.cs` (add `PlayMetadata`)
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Application/Requests/Remote/RequestPlayerCommand.cs` (add `QueueSourceKindEnum? SourceKind`, `Guid? MetadataID`; validate and list `PlayMetadata`)
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Interfaces/Services/IPlayerService.cs`, `IPlaybackControlService.cs`; `Services/PlayerService.cs`, `PlaybackControlService.cs`, `RemoteCommandHandlerService.cs`
- Test: `Noxy.NET.Test/.../Remote/RequestPlayerCommandTest.cs`, `.../Presentation/PlaybackControlServiceTest.cs`, `.../Presentation/RemoteCommandHandlerServiceTest.cs`, `.../Presentation/PlayerServiceTest.cs`
- Also: any server-side or fake implementation of `IPlayerService`/`IPlaybackControlService` the build reports; the `PlayerCommandEnum` list in `PlaybackControlServiceTest.cs:104`.

**Interfaces:**
- Consumes: the kinds and `MetadataID` from Task 2.
- Produces: `Task StartMetadata(QueueSourceKindEnum kind, Guid metadataID, Guid mediaFileID, LibrarySortEnum sort, bool descending, string search)` on both interfaces. `kind` must be `Artist`, `Album` or `Genre`; anything else throws `ArgumentOutOfRangeException`.

- [ ] **Step 1: Write the failing tests:**
  - `RequestPlayerCommandTest.PlayMetadata_RequiresAKindOfMetadata_AMetadataID_AMediaFile_AndASort` (each missing one, and `SourceKind = Library`, gives an error; all valid gives none).
  - `PlaybackControlServiceTest`: `StartMetadata` on an active device starts it locally; on a controller routes a `PlayMetadata` command with all fields (follow the existing `PlayPlaylist` test at line ~239).
  - `RemoteCommandHandlerServiceTest.ReceivedPlayMetadata_StartsItOnTheLocalPlayer` (follow `ReceivedPlayLibrary_…`).
  - `PlayerServiceTest.StartMetadata_Album_BuildsAQueueWithAMetadataSource` (source `Kind == Album`, `MetadataID` set, first item is the start file).
- [ ] **Step 2: Run** those classes. Expected: FAIL.
- [ ] **Step 3: Implement** following `StartLibrary`/`PlayLibrary` end to end: `PlayerService.StartMetadata` calls `StartSource(new() { Kind = kind, PlaylistID = null, MetadataID = metadataID, Sort = sort, Descending = descending, Search = search }, mediaFileID)`; `PlaybackControlService.StartMetadata` calls `Route(...)` with `Command = PlayMetadata`; `RemoteCommandHandlerService` handles `PlayMetadata`; `RequestPlayerCommand.Validate` gets the new case in both the error arms and the pass-through list.
- [ ] **Step 4: Run** the four classes and the whole suite (no filter). Expected: all PASS.
- [ ] **Step 5:** `git add` any new files.

### Task 4: Table kinds and the Queue layout

**Files:**
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Enums/TableKindEnum.cs` (`MediaFiles`, `Queue`; remove `Library`, `Playlist`)
- Modify: `.../Presentation/Models/TableLayout.cs` (add `public static TableLayout QueueDefault`, and `public static TableLayout DefaultOf(TableKindEnum kind)`)
- Modify: `.../Presentation/Extensions/FeatureTableLayoutStateExtension.cs` (`LayoutOf` falls back to `TableLayout.DefaultOf(table)`)
- Check: `FeatureTableLayoutReducers.cs` (the reset reducer removes the entry, so the default of the kind applies), `DeviceResetService.cs`, `TableLayoutSerializer`
- Modify: `Noxy.NET.MediaPlayer.App/Pages/Library.razor` and `Pages/Playlist.razor` (`Kind="TableKindEnum.MediaFiles"`)
- Test: `.../Presentation/TableLayoutTest.cs`, `FeatureTableLayoutTest.cs`, `DeviceResetServiceTest.cs`

**Interfaces:**
- Produces: `TableKindEnum.MediaFiles`, `TableKindEnum.Queue`; `TableLayout.QueueDefault` with shown set `{ State, Artist, Album, Duration }` (Select and Title are always shown); `TableLayout.DefaultOf(kind)` returns `QueueDefault` for `Queue` and `Default` for `MediaFiles`.

- [ ] **Step 1: Write the failing tests:**
  - `TableLayoutTest.QueueDefault_ShowsSelectStateTitleArtistAlbumDuration_InThatOrder` (via `ColumnList()`).
  - `TableLayoutTest.DefaultOf_GivesEachKindItsOwnDefault`.
  - `FeatureTableLayoutTest`: `LayoutOf(Queue)` with an empty state is `QueueDefault`; a width set for `Queue` leaves `MediaFiles` untouched and the other way round; reset of `Queue` brings `QueueDefault` back.
  - `DeviceResetServiceTest`: update the kinds the test expects (`MediaFiles`, `Queue`).
- [ ] **Step 2: Run** `-class "*TableLayoutTest"`, `*FeatureTableLayoutTest`, `*DeviceResetServiceTest`. Expected: FAIL / build errors.
- [ ] **Step 3: Implement** the enum, `QueueDefault`, `DefaultOf` and the extension change. Update the two pages' `Kind`. `PresentationConstants.TableLayoutKeyPrefix + table` makes the keys `...MediaFiles` and `...Queue` by itself.
- [ ] **Step 4: Run** the three classes, then the whole suite. Expected: PASS.

### Task 5: Section headings in `MediaFileTable`

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.App/Models/MediaFileTableHeading.cs`
- Modify: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/MediaFileTable.razor`, `.razor.css`
- Check: `Components/Table/*` in `Noxy.NET.UI.Shared` (`TableBodyVirtualize`, `TableRow`, `Index` striping)

**Interfaces:**
- Produces: `sealed record MediaFileTableHeading(Guid BeforeKey, string Text)` (the heading is drawn before the row with that key) and `[Parameter] public IReadOnlyList<MediaFileTableHeading> HeadingList { get; set; } = []` on `MediaFileTable`. `RowList` and every other parameter keep their meaning; pages that pass no `HeadingList` render exactly as before.

- [ ] **Step 1:** In `MediaFileTable`, build a private entry list (a row or a heading) from `RowList` and `HeadingList`, rebuilt only when either list instance changes (the same caching idea as `_layoutUsed`), and hand it to `TableBodyVirtualize`. A heading renders as one element spanning all columns (`grid-column: 1 / -1`), exactly one row high (`ItemSize` 48), `role="presentation"`, not draggable, not clickable, no context menu, styled like the Queue's `.divider` (`color: var(--color-muted)`, `font: var(--font-label)`, upper case, text at the bottom). Row striping (`Index`) counts rows only, so a heading does not shift the stripe. Drag-over and drop still use `RowList` keys only.
- [ ] **Step 2:** Make sure a heading is never selected by "select all", never played and never in `PlayingSet` (those already read `RowList`, so they must keep reading `RowList`, not the entry list).
- [ ] **Step 3: Compile-check** the App (command in Global Constraints). Expected: build succeeds.
- [ ] **Step 4:** Run the whole unit suite. Expected: PASS (nothing in it covers Razor; this guards the other tasks).

### Task 6: Links

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Extensions/MetadataRouteExtension.cs`
- Modify: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/NameListCell.razor`, `.razor.css`; `MediaFileTable.razor` (Artist, Album and Genre cells); `QueueList.razor` and its `.razor.css` (artist and album cells); `Pages/Queue.razor` (the lookups the cells need)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/MetadataRouteTest.cs`

**Interfaces:**
- Produces: extension on `MetadataKindEnum`: `string ToRoute(Guid id)` returning `artist/{id}`, `album/{id}`, `genre/{id}` (relative, no leading slash, like `playlist/{id}`); `NameListCell` gets `[Parameter, EditorRequired] public required MetadataKindEnum Kind { get; set; }`.

- [ ] **Step 1: Write the failing test** `MetadataRouteTest.ToRoute_IsTheKindNameInLowerCase_AndTheID` for the three kinds.
- [ ] **Step 2: Run** `-class "*MetadataRouteTest"`. Expected: FAIL.
- [ ] **Step 3: Implement** `ToRoute`; run the test, expected PASS.
- [ ] **Step 4: `NameListCell`:** render each name as `<a href="@Kind.ToRoute(item.ID)" draggable="false">` separated by ", " inside the existing `.text` span, and the same anchors in the popover list. Each anchor stops propagation of click, double-click and context menu (`@onclick:stopPropagation`, etc., as the "more" button does) and only underlines on hover. The cut-text watcher (`Watch`/`Check`) still measures the `.text` span, so `Text` (the joined names) is still what it compares.
- [ ] **Step 5: Tables:** pass `Kind="MetadataKindEnum.Artist"` and `Kind="MetadataKindEnum.Genre"` to the cells in `MediaFileTable`; the Album cell becomes a `TableCell` holding an anchor to `MetadataKindEnum.Album.ToRoute(albumID)` with the same stop-propagation attributes when `entry.Row.MediaFile.AlbumID` is set, plain text otherwise. In `QueueList`, the artist cell becomes a `NameListCell` over `MediaOf(MediaFileIDOf(row))` names (artist map from `FeatureMetadataListState`, `ArtistIDList.ToItemList(map)`) and the album cell the same anchor; keep `class="cell"` sizing so the ellipsis still cuts.
- [ ] **Step 6: Compile-check** the App; run the whole unit suite. Expected: PASS.

### Task 7: Queue layout, fixed and resizable

**Files:**
- Modify: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/QueueList.razor`, `QueueList.razor.css`, `Noxy.NET.MediaPlayer.App/wwwroot/css/variables.css` (remove `--table-columns-queue`)
- Check: `MediaFileTable.razor.js` (the resize script and its `Attach`, `Detach`, `data-resize` contract)

**Interfaces:**
- Consumes: `TableKindEnum.Queue`, `TableLayout.QueueDefault`, `TableLayout.ToGridTemplate()` and `ActionTableLayoutChanged` from Task 4 and the existing table.
- Produces: `QueueList` columns taken from `StateTableLayout.Value.LayoutOf(TableKindEnum.Queue)`.

- [ ] **Step 1:** `QueueList` injects `IState<FeatureTableLayoutState>`, sets the scroller's `grid-template-columns` from `Layout.ToGridTemplate()` in a `style` attribute (as `MediaFileTable.GridStyle` does), and draws one header cell per `Layout.ColumnList()` entry in the order Select, State, Title, Artist, Album, Duration. Rows draw the same columns. The header row keeps its subgrid.
- [ ] **Step 2:** Resizing: the Artist and Album header cells carry the same `data-resize`, `data-min`, `data-max`, `data-width` attributes and a `resize` handle as `MediaFileTable` does. Load the same script module (`JS.GetComponentPath(typeof(MediaFileTable), local: true)`), call `Attach(_root, reference, nameof(ColumnResized))` once and `Detach` on dispose, and `ColumnResized` dispatches `ActionTableLayoutChanged(TableKindEnum.Queue, layout.WithWidth(column, widthPixel))`. Copy the handle styling from `MediaFileTable.razor.css` into `QueueList.razor.css` (do not import it).
- [ ] **Step 3:** No hide-columns menu and no sort headers on the Queue.
- [ ] **Step 4:** Remove `--table-columns-queue` from `variables.css` and the old `grid-template-columns` line in `QueueList.razor.css`.
- [ ] **Step 5: Compile-check** the App. Expected: build succeeds.

### Task 8: The pages

**Files:**
- Create: `Noxy.NET.MediaPlayer.App/Components/MediaFiles/MetadataFilePage.razor` (and `.razor.css` only if needed)
- Create: `Noxy.NET.MediaPlayer.App/Pages/Artist.razor` (`@page "/artist/{Id:guid}"`), `Pages/Album.razor` (`/album/{Id:guid}`), `Pages/Genre.razor` (`/genre/{Id:guid}`), each only rendering `<MetadataFilePage Kind="…" Id="Id"/>`
- Modify: `Noxy.NET.MediaPlayer.App/Resources/AppTexts.resx` and `AppTexts.Designer.cs` (strings below)
- Test: none (Razor); the pure parts are covered by Tasks 1 to 3.

**Interfaces:**
- Consumes: `ToAlbumSectionList()`/`Flatten()` (Task 1), `StartMetadata` (Task 3), `TableKindEnum.MediaFiles` (Task 4), `MediaFileTable.HeadingList` and `MediaFileTableHeading` (Task 5).
- Produces: `MetadataFilePage` with `[Parameter, EditorRequired] MetadataKindEnum Kind` and `[Parameter, EditorRequired] Guid Id`.

- [ ] **Step 1: Strings** (names are the builder's call, texts are fixed): disc heading `Disc {0}`; other-tracks heading `Other tracks`; search placeholders `Search this artist`, `Search this album`, `Search this genre`; gone messages `This artist no longer exists.`, `This album no longer exists.`, `This genre no longer exists.`; loading label.
- [ ] **Step 2: `MetadataFilePage`** is modelled on `Playlist.razor` and `Library.razor`: `@inherits BaseComponentPageFluxor`, `FullscreenPageClass`, `MediaFileHeader` (name from `StateMetadataList.Value.ItemMapOf(Kind)[Id].Name`, counts, `OnClearSelection`, `LibraryContextMenu` with the page's `RowSelection`, search in `CenterContent`, Play button in `EndContent`; no upload button, no playlist menu), then `MediaFileTable Kind="TableKindEnum.MediaFiles"`. State is page-local (`_sort`, `_descending`, `_search`, `_selection`, `_rowList`) and reset when `Id` changes, exactly like `Playlist.razor.OnParametersSetAsync`.
- [ ] **Step 3: Rows.** Source = `StateLibrary.Value.MediaList` filtered by `ArtistIDList`/`GenreIDList` contains `Id`, or `AlbumID == Id`; search uses the same `.Filter(search)` the Library uses; artist and genre apply `.Sort(sort, descending)` and show the sort headers; the album uses `ToAlbumSectionList()` over the filtered files and shows no sort (do not pass `OnSortChanged`, and clear `Sort`). `MediaFileTableRow` keys are the media file IDs. Rebuild only when `StateLibrary.Value.MediaList` is another instance, the search, the sort or `Id` changes.
- [ ] **Step 4: Album headings.** Build `HeadingList`: a `MediaFileTableHeading(firstRowKeyOfSection, "Disc N")` per disc section only when the unfiltered album has more than one disc, and `MediaFileTableHeading(firstRowKey, "Other tracks")` for the `Other` section when it has rows. Sections with no rows after the search have no heading.
- [ ] **Step 5: Gone and loading.** When `Id` is not in the metadata list of its kind and that list is not empty, show `MessageBox` with the "no longer exists" text (`StatusEnum.Warning`), as Playlist does for a deleted playlist; while the list is empty show the `Loader`. Empty results for an existing item show the table's `EmptyState` (`IsEmpty`) with the page's own texts.
- [ ] **Step 6: Playing.** Play (header) and `OnPlay` (double-click) call `ServicePlaybackControl.StartMetadata(kind-as-QueueSourceKindEnum, Id, mediaFileID, sort, descending, search)`: header Play starts at the first shown row, `OnPlay` at the row's media file. For an album pass `LibrarySortEnum.Title, false` (ignored by the source). Failures go to `ServiceToast.ShowError(exception.ToActionMessage())`, as the Library does. Map `MetadataKindEnum` to `QueueSourceKindEnum` by name.
- [ ] **Step 7: Compile-check** the App. Expected: build succeeds with no new warnings from these files.

### Task 9: Verify and hand over

- [ ] **Step 1:** Run the whole unit suite: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`. Expected: all pass (about 3300 plus the new ones).
- [ ] **Step 2:** Build the App into a scratch folder (command in Global Constraints). Expected: success.
- [ ] **Step 3:** `git add` every new file; `git status` shows no stray `.superpowers/` folder.
- [ ] **Step 4:** Report to the user, plainly, that Razor, CSS and JS are compile-checked only, and list for them to check by hand: clicking an artist, an album and a genre name in the Library, a playlist and the Queue (also the "show all names" popover); that a name click neither selects the row nor starts playback; the album page with one disc, several discs and songs without track numbers; the heading rows when scrolling a long album (no gaps, no shifted stripes); search on the album page hiding empty sections; widths set in the Library appear in a playlist and on the new pages and not in the Queue; Queue widths survive scrolling and a restart; Play and double-click on each page, including from another device.
