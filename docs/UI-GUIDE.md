# UI guide: restyling the MediaPlayer screens

Everything below is wired and tested. The components in `Noxy.NET.MediaPlayer.App/Components` only read state and call services, so you can rewrite their markup and CSS freely.

## Styling

- All values live in `App/wwwroot/css/variables.css` (colours, gaps, fonts, sizes, glass, table columns) and `breakpoints.css` (the one place the narrow-window condition is written, plus `--layout-narrow`).
- Component CSS (`*.razor.css`) may only use `var(--…)`. `StyleRuleTest` fails the unit tests on a literal or an undefined variable, so a new variable goes into `variables.css` first.
- Theme: `theme="Light|Dark"` on the root element swaps `--color-primary` and `--color-complementary`.

## Components (all in `App/Components`)

| File | What it is | Reads / calls |
|---|---|---|
| `Layout/MainLayout` | shell: header, sidebar, centre, player bar; shows `Login` when signed out | `FeatureShellState`, `FeatureSessionState` |
| `Layout/Header`, `Sidebar` | hamburger, search, offline note, sign out; sections and playlist links | `FeatureLibraryState.Search`, `FeaturePlaylistListState` |
| `Layout/PlayerBar`, `QueuePanel`, `DevicePicker` | transport, seek, volume, modes, queue, devices | `FeaturePlayerState`, `IPlaybackControlService`, `IRemotePlaybackService`, `IQueueService` |
| `Pages/Login` | sign in, create account, Google, server address | `ISessionService`, `IServerAddressStorage`, `IAppStartupService` |
| `Pages/Home`, `PlaylistCard`, `ContinueCard` | recent playlists, Continue | `IHomeService`, `IPlaylistService`, `IPlaybackControlService` |
| `Pages/Library`, `ActionsMenu`, `ConfirmActionDialog`, `FileStatusIcon`, `GlassPanel` | library table and bulk actions | `FeatureLibraryState`, `ILibraryActionService` |
| `Pages/Playlist`, `NewPlaylistDialog` | playlist detail, reorder, modes | `IPlaylistService`, `IMetadataStore` |
| `Pages/Account`, `Settings`, `DeviceNameField` | account, theme, synced settings | `ISessionService`, `ISettingService`, `IDeviceService` |
| `Pages/Youtube`, `Bandcamp` | placeholders | none |

## State you can bind to (Fluxor, `Presentation/Features`)

`FeatureLibraryState` (media, visible list, search, sort, selection, file states), `FeaturePlaylistListState`, `FeaturePlayerState.Snapshot`, `FeatureSessionState` (signed in, offline, retrying, restored), `FeatureDownloadState` (bulk progress), `FeatureShellState` (sidebar). Inherit `FluxorComponent`, inject `IState<T>`, dispatch the `Action…` records. Reducers are unit tested.

## Services (`Presentation/Interfaces/Services`)

- Play and queue: `IPlaybackControlService` (every play command, queue edits, transfer, continue). Sends to the active device when this one is a controller.
- Bulk actions: `ILibraryActionService` (download, play next, add to queue, save as file, add to playlist, remove from device, delete from library, plus `GetDisabledReason`).
- Playlists: `IPlaylistService`. Home: `IHomeService`. Settings: `ISettingService`. Devices: `IDeviceService`, `IRemotePlaybackService`.
- Errors: `exception.ToActionMessage()` / `ToSignInMessage()` give text that is safe to show.

## Where to look when something is missing

- A new piece of screen state: add a `Feature…State` plus actions and a reducer, then dispatch it from `StateBridgeService`.
- A new bulk action: add it to `LibraryActionEnum`, `ILibraryActionService` and `ActionsMenu`'s item list (one entry).
- A new sign-in provider: one more entry in the provider list in `Login.razor`.

## Not built

Android, browse by genre/artist/album, cover art, the YouTube and Bandcamp integrations. `UI` libraries (`Noxy.NET.Shared.UI.*`) are shared with the entity management apps: changes to `Table`, `Collapsible` and the others affect those too.

---

# Magpie (`Noxy.NET.PoE2ItemFilter.WindowsApp`)

The shell and pages of the filter editor. Design: `docs/specs/poe2itemfilter/2026-12-09-desktop-ui-design.md`.

## Shell and breakpoints

- `AppLayout` holds the left sidebar (`FilterSidebar`), the main area (the page) and the right sidebar (`RightSidebar`). Which sidebars are open lives in `FilterShellState` (`Presentation/Features/Shell`); the reducers there are unit-tested.
- Three layouts, set in `wwwroot/css/breakpoints.css` (`--layout-medium` at 80rem, `--layout-narrow` at 45rem). `BreakpointWatcher` reads the flags and `AppLayout` dispatches `ShellLayoutChangedAction`. Wide: both sidebars beside the main area, always shown,
  no toggle buttons. Medium: the left sidebar always shown; the right one slides in over the content (toggle button at the end of the bar). Narrow: the main area only; either sidebar slides in over it, one at a time. A scrim dims the content while an overlay
  sidebar is open, and a click on it closes the sidebar. The rules are in `FilterShellState` and its reducers.
- Dark only: `variables.css` sets `color-scheme: dark`. `--font-family-game` is the one Magpie-only variable (the preview chip's in-game font).

## Pages and components

| Where                                               | What                                                                                                                                                                                                              |
|-----------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Pages/Home`                                        | the overview: `GroupOverview` (a `CardGrid` of `GroupCard`s; two or three columns as the main area widens)                                                                                                        |
| `Pages/Library` (`/library/{tab}`)                  | `LibraryTabs`: a link per tab (Colors, Blocks, Groups, Filters, Trash) and the list of the chosen one; every list is a `LibraryList` of rows with a name search, a count and a ⋮ menu (Rename, Duplicate, Delete) |
| `Pages/Group` (`/library/groups/{id}`)              | `GroupPage`: breadcrumb, name, add block (new, or from the library), `GroupBlockList` of draggable `BlockRow`s, the usage hint                                                                                    |
| `Pages/Block` (`/library/blocks/{id}[?group={id}]`) | `BlockPage` with the `BlockInspector`; `?group=` names the group it was opened from (the "Remove from group" item), `?from=library` marks that it came from a library list                                        |
| `Pages/GroupMoved` (`/group/...`)                   | the old addresses: redirect to the ones above                                                                                                                                                                     |
| `Layouts/FilterSidebar`                             | filter name, Compile and save, actions menu, the group list (a click opens the group; the open group lists its blocks indented under it; drag to reorder; "⋮" menu on hover or when active)                       |
| `Layouts/RightSidebar`                              | the colors (`ColorEditor`), which belong to the whole filter                                                                                                                                                      |
| `Inspector/BlockBaseTypes`                          | the Base types tab: search, categories, items; edits a `BaseTypeBrowser` and changes the block at once                                                                                                            |

## Rules this app follows

- Frequent actions are ghost icon buttons; the rest sit in a `ContextMenu` behind a "more" button. Deleting a library item opens `DeleteItemDialog`, which says what the delete costs (`DeleteConsequenceText`) and moves it to the trash; only a delete for good
  (Delete forever, Empty trash) asks by `ConfirmText` (click again). Removing a block from a group or a group from a filter is not a delete and asks nothing.
- "Used in N" (`UsageHint`) with a question mark that opens the list of what uses the item (`UsageList`); the wording is `UsageText`. The trash (`LibraryTrashList`) says before a restore what comes back (`TrashText`), and a restore also brings back what the
  item needs from the trash.
- An editor is a page of the library, and its address says where it was opened from: `EditorBreadcrumb` shows the way, and `FilterLocation.Up()` is where a delete or a remove leaves to.
- A group card summarises (counts, preview chips); nothing nests in a collapsible. Wording of counts comes from `CountText`.
- `StyleRuleTest` (Magpie copy in `Noxy.NET.Test.UnitTest/PoE2ItemFilter`) fails on colour, font, duration or size literals in component styles.
- Ctrl+S compiles and saves, Ctrl+E exports the JSON (`HotkeyWatcher`).
