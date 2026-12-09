# Phone: edit a song

Status: draft, waiting for review (2026-12-09).

## Intent

The phone and the Windows app should do the same things. Today the phone's song page (`Pages/Song.razor` with `SongDetails`) only shows a song's details; nothing on the phone changes a title, a track number, or a song's artists, album or genres. This adds
editing to that page, in the same way as the Windows song page, so both apps are feature complete for songs.

## Goals

- Edit the plain fields on the phone: title, subtitle, year, track, disc, comment.
- Set a song's artists, album and genres on the phone, including making a new artist, album or genre while choosing.
- Save everything with one action; leaving with unsaved changes asks first.
- Show which playlists contain the song, as Windows does.
- Reuse the shared logic (`SongEdit`, `FormModelEditMedia`, `MetadataSetModel`, `ISongSaveService`). No server or shared-model change is expected.

## Non-goals

- The Windows file section (`SongFileSection`) and the lyrics editor: the phone already has its own lyrics editor page.
- Editing several songs at once on the phone (the Organise page is a separate matter).
- Changing the Windows app.

## Anti-goals

- A second copy of the edit and save logic for the phone.
- A page that saves field by field behind the user's back: one Save, one Discard, as on Windows.

## Constraints

- The project's UI rules apply: components only (pages compose), no inline logic in markup, outlined buttons with `Appearance` set, one class per file, texts in `AndroidTexts.resx`, scoped CSS with `::deep` where a class reaches a child component (skill
  `blazor-scoped-css`).
- Pickers use the bottom sheet the rest of the phone uses (`BottomSheet` with history state, so Android back closes it, as `SettingHelp` and `PlaylistMenu` do).
- Pre-production: no compatibility code.

## Approaches considered

1. **Same as Windows (chosen).** The fields are always inputs; the header has Discard and Save; leaving with unsaved changes asks. Closest to the Windows app, and `SongEdit` is used as it is.
2. **Tap a row, edit in a sheet, save at once.** Fits a phone, but saves field by field (several server calls), has no leave guard, and does not use `SongEdit`'s save of everything. Rejected by the user.

The user also chose bottom sheets, as elsewhere on the phone, for artist, album and genre.

## Design

### The page

- `Pages/Song.razor` still only composes. A new component (name for the builder) holds an edit: a `SongEdit` for the song as the library has it, kept in step with it through `SongEdit.Follow`, as `SongContent` does on Windows.
- Header: two icon buttons, undo (Discard) and save. Both are disabled until `SongEdit.IsDirty` or there is typing not yet handed over (as `WebFormContext.HasPendingInput` on Windows). Save shows a loading state while it runs. A failed part is reported without
  stopping the others, per `ISongSaveService.Save`.
- Fields: title, subtitle, year, track, disc and comment as inputs, using `FormModelEditMedia`. Enter saves, as on Windows.
- Relations, as in the Windows `SongRelationRow`: Artist, Album and Genre are rows with a label, the items as links (comma separated, each opens its artist, album or genre page, as `SongDetailLinks` does now) and an edit icon at the end that opens the picker
  sheet. "None" is shown when empty. The row shows the pending choice, not the saved one, and is marked while it waits for Save. **The links stay; nothing is dropped.**
- Album artist: Windows has no row or picker for it, so the phone keeps its read-only row of links with no edit icon. The picker for it is not part of this work.
- The cover is the art of the album as chosen now, saved or not (Windows `SongHeader`); a subtitle shows under the title when there is one. The lyrics row links to the lyrics pages the phone already has.
- Duration and size stay as read-only lines.
- Leaving with unsaved changes (Back button, Android back, a link): a prompt with Save, Discard and Stay. Windows uses `NavigationLock` and `UnsavedChangesDialog`; the phone needs the same, tied to its history state so Android back is covered.

### The picker sheet

- A bottom sheet headed by the kind ("Artists", "Album", "Genres"), with a search field and a "+" for a new item (the same item form Windows uses, `MetadataItemDialog`, or the phone's equivalent).
- Artists and genres: a checklist. Album: one choice, with a "No album" row first.
- A Done button hands the choice to the page and closes the sheet; it does not save. Closing the sheet any other way leaves the page's choice as it was. This is `MetadataSetModel` with the hand-back of `MetadataSetDialog` (`InitialModel`, `OnChosen`).
- A new item is chosen at once, as on Windows.

### Playlists section

- A read-only list of the playlists that hold the song, with their art and name; tapping one opens it. Loading, failed and empty states as on Windows (`SongPlaylistSection`).

## Left to the builder

- Component names and split, layout and spacing, the texts, and the exact leave-guard mechanics on Android.
- Whether the Windows `SongHeader` (picture, quick edits) has something the phone page needs; and whether Windows gates editing on a right. The phone follows what Windows does.
- Tests for the page logic that is not already covered by `SongEdit`'s tests.

## Built (2026-12-09)

As above, with these differences:

- Links stay on the relation rows; an edit icon at the end opens the picker (as Windows).
- The new-item form in the picker takes a name (and a weight for artists and genres). For an album, its artists and its picture are still set on Windows.
- The lyrics row shows the lyrics title as text. It is not a link, because the phone's lyrics editor page is still empty.
- The header's undo and save buttons reach the page through `SongEditSession` (scoped). The picker and the leave prompt are history-state bottom sheets; the leave guard lets a step to the same address through, which is how sheets open and close.
- Windows menu texts "Edit…" are now "Edit song details" and "Edit playlist", as on the phone.
- `Components/Library/SongDetails` is no longer used.

To check on the phone (the look and the history behaviour are unchecked): edit and save each field; pick artists, album and genres, including a new one; the colour of a choice that is not saved; Discard; Android back on a page with changes, and with a sheet
open; leaving by a link; a failed part; the playlists list; the song deleted while the page is open.
