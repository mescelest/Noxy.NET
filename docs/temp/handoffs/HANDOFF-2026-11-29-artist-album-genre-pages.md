# Handoff: artist, album and genre pages (2026-11-29)

## State

The feature is implemented and reviewed. Nothing is committed (standing rule: never commit; new files are `git add`ed). Unit suite: 3418/3418 pass (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`). The MAUI App compiles (`dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.App/Noxy.NET.MediaPlayer.App.csproj -f net10.0-windows10.0.19041.0 -p:OutDir=<scratch>/`). **No Razor, CSS or JS has been run**: the pages have never been seen in the app.

Read first:
- Spec: `docs/specs/mediaplayer/2026-11-29-artist-album-genre-pages-design.md`
- Plan: `docs/temp/plans/2026-11-29-artist-album-genre-pages.md` (all 9 tasks done)
- Ledger with every ruling and the final-review fixes: `docs/temp/ledger-artist-album-genre-pages.md` (git-ignored)

## What was built

- **Pages:** `Pages/Artist.razor`, `Album.razor`, `Genre.razor` (routes `/artist|album|genre/{Id:guid}`), each only renders `Components/MediaFiles/MetadataFilePage.razor`. The component holds the page-local sort, search and selection, filters `FeatureLibraryState.MediaList` on the client, and uses `MediaFileTable`.
- **Album sections:** `Presentation/Extensions/AlbumSectionExtension.cs` (`ToAlbumSectionList`, `Flatten`), used by the page and by the album queue source so both order the same way. Disc headings only when more than one disc; last section "Other tracks".
- **Section headings in the table:** `MediaFileTable` has `HeadingList` (`App/Models/MediaFileTableHeading.cs`), `IsSortable`, `ShowLinks`. Headings are entries of a private `TableEntry` record, 48px rows; the heading `@key` is `heading-{guid}`.
- **Links:** `Components/MediaFiles/MetadataLink.razor` (plain click navigates; ctrl, shift, middle and right-click do not; double-click and right-click do not reach the row). Used by `NameListCell` (artist and genre names) and the Album cell, in the table and the Queue. Organise sets `ShowLinks="false"`. `Presentation/Extensions/MetadataRouteExtension.cs` gives the routes.
- **Layouts:** `TableKindEnum` is now `MediaFiles` (Library, Playlist, the three pages) and `Queue`. `TableLayout.QueueDefault` and `DefaultOf(kind)`. `QueueList` takes only the widths from the stored Queue layout, has resize handles (reusing `MediaFileTable.razor.js`) and inherits `BaseComponentElementFluxor`. `--table-columns-queue` removed.
- **Playback:** `QueueSourceKindEnum` has `Artist`, `Album`, `Genre`; `ResponseQueueSource.MetadataID`; `PlayerCommandEnum.PlayMetadata` with `RequestPlayerCommand.SourceKind` and `MetadataID`; `StartMetadata` on `IPlayerService` and `IPlaybackControlService`; `QueueSourceService.LoadMetadata`. `Queue.razor` names these sources in the "Queued from ..." heading.
- **Strings:** appended to `Resources/AppTexts.resx` and `AppTexts.Designer.cs` by hand (`MetadataPage*`, `ArtistSearch/Gone`, and so on).

## To do tomorrow

1. **Restart the API** with the new build. The running one predates `PlayMetadata`, so remote play and transfer from these pages fail until it is restarted.
2. **Check by hand in the app** (nothing here could be run):
   - Name links in the Library, a playlist and the Queue (also the "show all names" popover); plain click navigates, ctrl+click only ticks, right-click on a name does nothing.
   - Album page with one disc, several discs and songs without track numbers; heading rows while scrolling a long album (no gaps, stripes not shifted); search hiding empty sections. The duplicate-key crash fixed in review was on exactly this path.
   - Widths set in the Library appear in a playlist and on the new pages and not in the Queue; Queue widths survive scrolling and a restart.
   - Play and double-click on each page, including to another device.
   - Organise unchanged (names plain, click ticks the row).
3. Decide on the open question: right-click on a name currently does nothing; the reviewer suggested letting it open the row menu (spec forbids it).

## Known and deferred

- Deleting the last artist or genre while its page is open shows the loader forever instead of "gone" (`FeatureMetadataListState` has no loaded flag).
- A search with no match shows "No songs" rather than a no-match text.
- `MetadataFilePage` recomputes the metadata item lists several times per render (cache by state reference as `Queue.razor` does).
- Songs added to an artist, album or genre while it plays do not join the queue (only the Library source does that).
- The first reviewer (Fable) stopped on a credits limit; the review was rerun on Opus.

## Notes for the next session

- `git add -A` was run on the project folders once, which also staged some of the user's unstaged edits (for example `MediaFileTable.razor`). Nothing was committed or lost. Only `git add` new files from now on.
- Project rules: one class per file, no float `==`, ask before new CSS variables, "song" only in mediaplayer UI strings, no compat or backfill (pre-production), no commits.
