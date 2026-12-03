# Song page

## Intent

A song has no page of its own today. To change its details the user opens a dialog of plain text boxes, where artist, album and genre are typed by hand, so a typo quietly makes a new artist. The user wants a page for one song where the **presentation is the
focus**: a big cover and the song's details laid out nicely, easy to edit, with artists, album and genres **chosen from what the library already knows**.

## Goals

- A page for one song at `/song/{id}` *(my call for the route, like `/artist/{id}`)*.
- A large cover, then the title, artists, album and genres as the main text. Artists, album and genres are links to their pages.
- Choosing artists, album and genres uses the picker of the Organise page (`MetadataSetDialog`), which already searches and creates a new item with "+". The picker hands back what the user chose instead of saving it, and each caller decides what happens next:
  the Organise page commits at once, as it does today (what the user sees and does there does not change), and this page keeps the choice until the page's Save. The picker is opened with this one song's current relations.
- The plain fields (title, subtitle, year, track number, disc number, comment) are a **form with a Save button**. Leaving the page with unsaved edits asks first (save, discard or stay).
- Other parts of the page: duration and file details, the lyrics (open or edit), the playlists that hold the song, and the play button and the usual song menu.
- The **Edit** item of the song context menu goes to this page instead of opening the edit dialog. The edit dialog is then no longer used and is removed *(the context menu is its only caller)*.
- "Open" on a song result of the global search (see `2026-12-01-global-search-design.md`) goes to this page.

## Non-goals

- Editing several songs at once. The Organise page and the selection menus keep doing that.
- A change in how the Organise page behaves for the user. Only the code moves: the Organise page saves what the picker returns, immediately.
- A new way to change the cover.

## Anti-goals

- Losing typed or chosen edits silently when the user navigates away, closes the window or opens a picker.
- A page that looks like the old dialog stretched to full width: it is not a form on a plain background first.
- Two sources of truth: the page showing relations that differ from what Save will write without saying so. A pending (unsaved) choice is shown as pending.

## Constraints

- Plain fields are saved through `IMediaEditService.Edit`; the form model's limits are the server's (`FormModelEditMedia`). Artist, album, album artist and genre leave the form text boxes: they are chosen with the picker (the model and the service are changed
  so the text fields are no longer sent). The relations are written through the metadata action service (as `MetadataSetDialog` does today for a set of songs); the builder finds the call.
- **One Save for everything** (decided with the user): the page's Save writes the plain fields and the chosen artists, album and genres together. If one of the calls fails, the page says which part was not saved and keeps the rest of the edits so the user can
  try again *(my call: there is no transaction across the calls)*. Creating a new artist, album or genre with "+" in the picker creates the item itself at once, as it does on the Organise page; only linking it to this song waits for Save.
- Repository conventions apply (one class per file, no magic strings, texts in `AppTexts`/`PresentationTexts`, UI text says "song", `docs/UI-GUIDE.md`, reuse existing controls, fixed row heights).
- The song is read from the Library state by ID; a song that is gone (deleted on another device) shows the usual not-found page.

## Approaches

- **A. One Save for everything, picker only picks (chosen by the user).** One save moment and one "leave without saving" question for the whole page. Trade-off: `MetadataSetDialog` stops saving by itself and returns the choice (a small internal change), and
  the Organise page saves what it returns, so it behaves as before.
- **B. Edit in place, saving each field on blur.** Quick for one typo and looks less like a form, but means a save per field and no single "leave without saving" question. Not chosen by the user.
- **C. Form with Save, picker saves on its own.** Reuses the picker unchanged, but two save moments on one page and a leave-page question that covers only the plain fields. Rejected by the user.

## Design

### The layout

- A header: the cover large on the left (on a narrow window above), and to its right the title, the artists (links), the album (a link) and the genres (links). Next to each of artists, album and genres sits an edit button that opens `MetadataSetDialog` for
  that kind with this song.
- Play button and the "⋯" song menu (`LibraryContextMenu` with this one song) in the header.
- Below, in quieter weight, the form: title, subtitle, year, track, disc, comment, with Save. Then read-only details (duration, file size, type, whether it is held on this device) and the sections for lyrics and playlists.
- Which existing controls draw the cover, the links and the cards is for the builder to choose from what the Album and Artist pages use.

### Leaving with unsaved edits

- The form is dirty when a plain field differs from the song. When it is dirty and the user navigates inside the app (sidebar, a link, back) or opens another song, a dialog asks: **Save**, **Discard**, **Stay**. Save saves and then goes on; Stay cancels the
  navigation. Closing the window also asks if the platform allows it *(my call: the builder checks what MAUI allows)*.
- The page is dirty when a plain field or a chosen artist, album or genre differs from the song. Opening a picker does not count as leaving and does not lose edits.

### The song menu

- The `Edit` item of `LibraryContextMenu` navigates to `/song/{id}` and keeps its current condition (one song). `EditMediaDialog` and its use in the menu are removed.

### Search

- The global search's `Open` for a song navigates to this page. (Until this page exists, search Enter on a song plays it; the plan's `SearchActionService.Open` is wired to this route when the page is built.)

### Tests

- The form model and the edit service without artist, album and genre; the dirty check (changed, changed back, unchanged).
- By hand (the user runs them): the page for a song with several artists and genres; each picker and cancelling it; Save writing fields and relations together; a failing part reported; leaving with edits (save, discard, stay); the Organise page still saving
  its own choices; the edit menu item; a song deleted elsewhere.

## Left to the builder

- Layout details, the cover size and fallback, and the narrow-window arrangement.
- How the unsaved-edits guard hooks into navigation (Blazor's navigation lock) and whether the window close can be guarded.
- Whether the lyrics and playlist sections show lists or only links.

## Built

- Server: `GET /api/Media/{id}/PlaylistList` (`QueryMediaPlaylistList`), client `IPlaylistService.GetListByMedia`.
- `SongEdit` (form + one pending `MetadataSetModel` per kind, `ChangedPartList`, `Rebased`) and `ISongSaveService` (no transaction: parts Fields, Artist, Album, Genre save one after the other; a failed part stays an edit and is named in the warning toast).
- `MetadataSetDialog` hands its choice back (`InitialModel`, `OnChosen`) instead of saving when the song page opens it.
- Page: `Pages/Song.razor` holds the state and composes `Components/Songs/*` (layout, header with cover and linked artists/album/genres, details form, file, lyrics and playlist cards). Leaving with unsaved changes asks through `UnsavedChangesDialog`.
- The library menu's Edit item opens the song page; `EditMediaDialog` and `FormEditMedia` are gone.
- `Int64Extension.ToSizeText` is shared with the device section.
