# Phone: Edit a Song Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The phone's song page edits a song as the Windows song page does: fields, artists, album and genres, Save and Discard in the header, a leave guard, and the playlists the song is in.

**Architecture:** The edit logic is shared and tested already (`SongEdit`, `FormModelEditMedia`, `MetadataSetModel`, `ISongSaveService`); the phone gets screens only. The page body owns one `SongEdit`; the header's two icon buttons reach it through a small scoped service, as `InviteListNotifier` does for the invite button. Pickers are history-state bottom sheets (`BottomSheet` + `RowMenuNavigation`).

**Tech Stack:** .NET 10 MAUI Blazor (Android), Fluxor, xunit v3 (unit tests do not reference the App project, so the screens are build-checked and then checked on the phone).

**Spec:** `docs/specs/mediaplayer/2026-12-09-phone-song-edit-design.md`. The Windows pages to mirror: `WindowsApp/Components/Songs/` (`SongContent`, `SongHeader`, `SongRelationRow`, `SongDetailsForm`, `SongPlaylistSection`, `SongLyricsRow`) and `WindowsApp/Components/Dialogs/MetadataSetDialog.razor`, `MetadataItemDialog.razor`, `UnsavedChangesDialog.razor`.

Paths are under `Noxy.NET.MediaPlayer/` unless they start with `docs/` or `Noxy.NET.`. `App/` is `Noxy.NET.MediaPlayer.AndroidApp/`, `Win/` is `Noxy.NET.MediaPlayer.WindowsApp/`.

## Global Constraints

- **Never commit.** `git add` new files only. Name every deletion to the user first; no `rm`.
- Load the `blazor-scoped-css` skill before any `*.razor.css`. Kebab-case classes; `::deep` chains start at your own element with `>` all the way; no outer margin on a component's root; ask before adding a CSS variable.
- Pages only compose components. No ternaries or `&&` in markup. Switches list every enum case. Required parameters use `[EditorRequired]`; reference-type parameters keep a field and `[AllowNull]`, enums/bools/ints are nullable with a `*Current` property.
- Buttons set `Appearance` (outline or ghost, never the default filled). Controls and row heights match the rest of the phone.
- UI text goes in `App/Resources/AndroidTexts.resx` (and the Designer) and says "song". Group expression-bodied members by modifier. No `Async` suffix without a sync twin. One class per file.
- Pre-production: no compatibility code.
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"`. App build: `dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp -p:OutDir=<scratchpad>/appout/`.

## Review Focus

1. Opening a picker or the leave prompt is itself a history step to the same address; the leave guard must let those through, or no sheet opens on a dirty page (Task 5).
2. Android back on a dirty page asks; back with a sheet open closes the sheet first and does not ask (Task 5).
3. A song changed from another device while editing: the edit follows (`SongEdit.Follow`) and the fields the user touched stay (Task 5).
4. A save where one part fails: what went through is shown as saved, the failed part stays an edit, and the toast names it (Task 5).
5. A song deleted while its page is open shows "song gone", not an exception (Task 5).

---

### Task 1: Get rid of "Edit…" (the phone's wording stays)

Windows has two menu items that just say "Edit…": the song's (`AppTexts.LibraryEdit`) and the playlist's (`AppTexts.PlaylistEdit`). The phone says "Edit song details" (`AndroidTexts.MenuEditSong`) and "Edit playlist" (`AndroidTexts.PlaylistEdit`). The phone's texts are the right ones, so Windows changes and the phone does not.

**Files:**
- Modify: `Win/Resources/AppTexts.resx` (`LibraryEdit`, `PlaylistEdit` values)

- [ ] `LibraryEdit` → `Edit song details`; `PlaylistEdit` → `Edit playlist`; keep the comments. The Designer needs no change (names unchanged). Search `Win/` for any other text that is only "Edit…" (grep `Edit…`) and tell the user if one turns up.
- [ ] Run `*ResourceText*`: PASS.

### Task 2: Header buttons and the service behind them

**Files:**
- Create: `App/Services/SongEditSession.cs`, `App/Components/Songs/SongEditButtons.razor`
- Modify: `App/MauiProgram.cs` (register scoped, next to `InviteListNotifier`), `App/Services/PageLocation.cs`, `App/Components/Layouts/AppHeader.razor`, `App/Resources/AndroidTexts.resx` + Designer

**Interfaces:**
- Produces: `SongEditSession`: `bool CanSave`, `bool IsSaving`, `event Action? Changed`, `void Set(bool canSave, bool isSaving, Func<Task> save, Action discard)` (raises `Changed`), `void Clear()` (raises `Changed`), `Task Save()`, `void Discard()`. `PageLocation.IsSong` (segment `song`).

- [ ] `SongEditSession` as above; `Save` and `Discard` do nothing when cleared.
- [ ] `SongEditButtons` (no parameters): two ghost icon buttons, undo (`AndroidTexts.SongDiscard`) and save (`AndroidTexts.SongSave`), both `disabled` unless `CanSave`, save with `Loading="IsSaving"`. Re-renders on `Changed`; unsubscribes on dispose.
- [ ] `AppHeader`: `@if (Location.IsSong) { <SongEditButtons/> }`.
- [ ] Build.

### Task 3: Picker sheet and the new-item form

**Files:**
- Create: `App/Components/Songs/MetadataPickerSheet.razor` (+ `.razor.css`), `App/Components/Songs/MetadataItemForm.razor` (+ css if needed), `App/Components/Songs/MetadataCheckList.razor` (+ css)
- Modify: `App/Resources/AndroidTexts.resx` + Designer

**Interfaces:**
- Consumes: `MetadataSetModel` (`Clone`, `StateOf`, `Toggle`, `Choose`, `IsNoAlbumChosen`), `IMetadataActionService.Create(kind, name, List<Guid>? albumArtistIDList)`, `FormModelMetadataItem`, `StateMetadataList.Value.ItemListOf(kind).FilterByName(text)`, `MetadataItem.MediaFileCount`.
- Produces: `MetadataPickerSheet` parameters: `Kind` (`MetadataKindEnum`, required), `MenuKey` (string, required, names the sheet in the history), `InitialModel` (`MetadataSetModel`, required), `OnChosen` (`EventCallback<MetadataSetModel>`). It starts from `InitialModel.Clone()` each time it opens; Done calls `OnChosen` with the clone and closes through `history.back`; closing any other way changes nothing.

- [ ] `MetadataPickerSheet`: a `BottomSheet` headed by the kind, as `MetadataSetDialog` does (read it, same texts where they exist, as new `AndroidTexts` entries with "song" wording): a search field and a ghost "+" button that opens the new-item form inside the sheet; artists and genres as a checklist, the album as one choice with "No album" first; a Done outline button. History state through `Navigation.OpenRowMenu(MenuKey)` / `IsRowMenuOpen`, as `SettingHelp` does; the sheet is opened by the caller.
- [ ] `MetadataCheckList`: rows with the phone's checkbox control (`InputControlCheckbox`, mixed state for `Mixed`), name, and count; "no match" text when empty. Phone twin of `Win/.../Organise/MetadataCheckList.razor`.
- [ ] `MetadataItemForm` (`Kind`, `OnCreated` as `EventCallback<Guid>`): a `WebForm` of `FormModelMetadataItem` with the name field and, for artist and genre, the weight field; submit calls `Create(kind, name, null)`, then sets the weight like `MetadataItemDialog.SendWeight` does (read it), shows server refusals through `context.HandleException`. **Decision for review:** for an album the phone form has the name only; choosing an album's artists and its picture stay on Windows for now (a smaller form on a phone); say so in the spec's Built section.
- [ ] The item just created is chosen at once: ticked, or the album (as `MetadataSetDialog.Created`).
- [ ] Build.

### Task 4: Relation rows

**Files:**
- Create: `App/Components/Songs/SongRelationRow.razor` (+ `.razor.css`)
- Modify: `App/Resources/AndroidTexts.resx` + Designer

**Interfaces:**
- Produces: `SongRelationRow` parameters: `Kind`, `Label` (required), `IDList` (`List<Guid>`, required: the choice as it stands now), `IsPending` (`bool?`), `OnEdit` (`EventCallback`).

- [ ] Mirror `Win/.../SongRelationRow.razor`: label, the items as links separated by ", " (`Kind.ToRoute(item.ID)`, as `SongDetailLinks` does), "none" text when empty, a ghost `edit` icon button at the end (`AndroidTexts` "Choose {0}" text for title and aria-label), `data-pending` while pending (CSS selects `[data-pending]`). Ids the lists do not know are left out.
- [ ] Build.

### Task 5: The page body

**Files:**
- Create: `App/Components/Songs/SongEditor.razor` (+ `.razor.css`), `App/Components/Songs/SongFieldsForm.razor` (+ css), `App/Components/Songs/LeaveSongSheet.razor`
- Modify: `App/Resources/AndroidTexts.resx` + Designer

**Interfaces:**
- Consumes: `SongEdit` (`Follow`, `Rebased`, `IsDirty`, `ChangedPartList`, `Model`, `SetModel`, `IsPending`, `Form`), `ISongSaveService.Save`, `WebFormContext<FormModelEditMedia>` (`Validate`, `HasPendingInput`, `Changed`), `SongEditSession` (Task 2), `MetadataPickerSheet` (Task 3), `SongRelationRow` (Task 4).
- Produces: `SongEditor` (`Song`: `ResponseMediaFile`, required). `LeaveSongSheet`: `Key` constant for the history step, `IsOpen`, `CanSave`, `OnSave`, `OnDiscard`, `OnStay`.

- [ ] `SongEditor`: port the logic of `Win/.../SongContent.razor` (read it whole): `_edit`, `_formContext`, `FollowSong`, `SetEdit`, `Save` (the same partial-failure handling and toasts, with `AndroidTexts` twins of `SongSaved`, `SongSavePartial`, `SongPart*`), discard. After every change it calls `Session.Set(...)`; on dispose `Session.Clear()`.
- [ ] `SongFieldsForm`: `WebForm` of `FormModelEditMedia` with title, subtitle, year, track, disc, comment (`InputGroupText`, `InputGroupInteger`, `InputGroupTextArea` as `SongDetailsForm` does); Enter saves.
- [ ] Body: cover (`AlbumArt` of the album as chosen now, `Edit.Model(Album).ChosenIDList()`), the form, then `SongRelationRow` for Artist, Album and Genre, each opening its own `MetadataPickerSheet` (`MenuKey` `song-pick-artist` etc., `InitialModel="Edit.Model(kind)"`, `OnChosen` → `Edit.SetModel`, then session update); the read-only rows kept from the old page (album artist as `SongDetailLinks`, duration, size) via `SongDetailText`.
- [ ] Leave guard: `<NavigationLock OnBeforeInternalNavigation="OnLeaving"/>`. `OnLeaving` returns without acting when the target is the current address (the sheets' history steps, including the leave sheet's own), when `_isLeaving`, or when not dirty; otherwise `PreventNavigation()`, remember the target, open `LeaveSongSheet` with `Navigation.OpenRowMenu(LeaveSongSheet.Key)`. Save-and-leave navigates once everything went through; Discard navigates at once; Stay closes the sheet.
- [ ] A song that is not in the library any more shows `EmptyState` `SongGone` (as `SongDetails` does), not the editor; the page decides, the editor takes a non-null song.
- [ ] Build.

### Task 6: Playlists, lyrics row, and the page itself

**Files:**
- Create: `App/Components/Songs/SongPlaylistSection.razor` (+ css), `App/Components/Songs/SongLyricsRow.razor` (+ css)
- Modify: `App/Pages/Song.razor`, `App/Components/Songs/SongEditor.razor`, `App/Resources/AndroidTexts.resx` + Designer

- [ ] `SongPlaylistSection(MediaFileID)`: port `Win/.../SongPlaylistSection.razor` (read it: how it loads the playlists of a song, states loading, failed, none); rows with `PlaylistArt` and name that open `playlist/{id}`.
- [ ] `SongLyricsRow(LyricsID)`: the lyrics title as a link to `lyrics-editor` and a "none" text, as `Win/.../SongLyricsRow.razor`; check what the phone's `LyricsEditor` page takes (route `/lyrics-editor`) and link the same way the song menu does (`SongMenu.razor:81`).
- [ ] Add both to `SongEditor`, below the relations.
- [ ] `Pages/Song.razor`: composes the editor with the song for `Id` (a small component picks the song from `StateLibrary` and shows `SongGone` or the editor; the page keeps only `<SongEditor.../>`-style composition).
- [ ] Build.

### Task 7: Finish

- [ ] Ask the user to confirm the deletion of `App/Components/Library/SongDetails.razor` and `.razor.css` (replaced by the editor); if confirmed, remove them. Keep `SongDetailLinks` and `SongDetailText` (still used). Delete resource texts nothing uses any more.
- [ ] Run all unit tests and the App build; both pass.
- [ ] Add a "Built" section to the spec, with the album-form decision (Task 3) and what to check on the phone: edit and save each field; pick artists, album and genres, including a new one; the pending mark; Discard; Android back on a dirty page, and with a sheet open; leaving by a link; a failed part; the playlists list; the Windows menus "Edit song details" and "Edit playlist".
- [ ] `git add` the new files.
