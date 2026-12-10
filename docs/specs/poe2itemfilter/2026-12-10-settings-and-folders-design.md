# Magpie settings and folders

Date: 2026-12-10
Status: built, not yet checked by hand in the running app

The first of two pieces. The second is the color library (colors as models, "Library" and "Filter specific"), which gets its own design and keeps its colors in the settings made here.

This takes the folder part of roadmap step 4. Autosave, the templates library, recent filters and readable JSON stay for later.

## Why

Today every save and export opens a dialog that knows nothing about where the files belong. Putting a filter into the game means finding the game folder by hand each time. The author wants Magpie to know the folders, and to be able to export their settings
with one button.

## Goals

- Settings in the right sidebar for the Path of Exile 2 folder and the export folder.
- A path input in the shared library.
- "Compile and save" puts the filter where the game reads it, with no dialog.
- Filter, group and block exports start in the export folder.
- One button exports the settings; another imports them.

## Non-goals

- The color library (next piece).
- Autosave, templates, recent filters, a new filter file format.

## Decided with the author

- The settings can be exported with a button. This mattered most to them.
- The settings are in the right sidebar, under a header, with a group for these settings and a group for the colors.
- The path input is part of the shared library.
- The two folders are settings. The defaults are:
    - game folder: `Documents\My Games\Path of Exile 2`
    - export folder: `Documents\My Games\Path of Exile 2\Magpie`
- "Compile and save" writes straight into the game folder and replaces the file with the same name.

## Approaches

How the settings are kept:

- **A. One JSON file in Magpie's app data (picked).** Exporting is writing the same content somewhere else, and it can be read and backed up by hand. The color library goes in it later.
- **B. A database.** Room to grow, but much more to build for a few values, and an export would need its own format anyway.
- **C. The Windows preferences store.** Least code for two paths, but a color library does not fit it and there is nothing to export.

## Design

### Settings in the right sidebar

There is no separate screen. The right sidebar, which holds only the colors today, gets the header "Settings" and two groups that can each be collapsed.

```
┌─────────────────────────────┐
│ Settings                    │
├─────────────────────────────┤
│ ▾ Colors                    │
│    Text | Border | Backgr.  │
│     Tier 1     ██        ⋮  │
├─────────────────────────────┤
│ ▾ Folders                   │
│    Path of Exile 2          │
│    …\Path of Exile 2    📁  │
│    Exports                  │
│    …\Magpie             📁  │
├─────────────────────────────┤
│ [Export settings] [Import]  │
└─────────────────────────────┘
```

- Colors comes first: it is used far more than the folders. In this piece it holds today's color editor as it is. The next piece splits it into "Library" and "Filter specific"; saving a color to the library is an item in the color's ⋮ menu, not a button on the
  row.
- Export and Import are outside the groups, because they cover everything in the settings.
- A change is saved at once; there is no Save button.

### A path input in the shared library

A new input in `Noxy.NET.Shared.UI` for choosing a folder or a file: it shows the path, shortened so that its end stays visible, with the whole path on hover, and a button that opens the system's dialog starting there. A path that does not exist is marked
under the field. It looks and sizes like the other inputs.

The shared UI library cannot open a Windows dialog itself, so it asks an interface; the Windows implementation goes in `Noxy.NET.Shared.Windows`, where other apps can use it too.

### Folders

- "Documents" is what Windows says it is, so a Documents folder moved to OneDrive is found.
- The export folder follows the game folder (`<game folder>\Magpie`) until the user chooses one of their own.
- The export folder is created when something is first exported into it. The game folder is never created by Magpie: if it is missing, the setting is wrong.

### Compile and save

Writes `<filter name>.filter` into the game folder. A toast says it was saved; the existing "Left out of the compiled filter" warning still shows. If the game folder does not exist, nothing is written and the toast says to set it in Settings. Characters a file
name cannot hold are replaced.

### Exports and imports

- Export filter and export group still ask for a file name, in a dialog that opens in the export folder.
- New: export a single block, from the block's menu, with the colors it uses. New: import a block into the open group.
- Import dialogs open in the export folder too.

### Export and import settings

- Export writes the settings to a file the user names.
- Import takes over each folder only if it exists on this PC, and says which ones were skipped. A file that is not a settings file changes nothing and says so. (When colors arrive, importing adds them to the library and removes none.)

## Claude's calls, for the author to check

- Exports keep a save dialog (starting in the export folder); only the compiled filter is written without asking.
- Settings are saved as they are changed.
- The header says "Settings", Colors is above Folders, and the export and import buttons are at the bottom.
- The path input gets its dialog through an interface, with the Windows part in `Noxy.NET.Shared.Windows`.
- Block export and import are included, because the author named blocks among the things exported.

## For the builder

- The Windows pickers used today cannot be told which folder to open in. Use whatever Windows dialog can; it stays behind `IFileDialogs`.
- Settings reading and writing sits behind an interface in `Application`, implemented in `Storage`, so it is tested without a window.
- A settings file that cannot be read gives the defaults and is not overwritten until the user changes a setting.
- File layout, names and the wording of toasts.

## Built (2026-12-10)

Where this differs from the design above, this section is what was built. The changes were asked for by the author while it was being built.

- **Sidebar.** The colors are as before and scroll; below them is the subheader "Settings" with the two folders and a checkbox. Export and import of settings are in the ⋮ of the subheader. Nothing collapses.
- **"Always export filter when saving."** A setting: Compile and save then also writes the filter's JSON into the export folder, without a dialog, and drops the recovery copy.
- **Path input.** `InputControlPath` and `InputGroupPath` in `Noxy.NET.Shared.UI`, asking `IPathPicker`. `Noxy.NET.Shared.Windows` implements it with the COM file dialogs (`ShellFileDialog`), which can be told where to open.
- **`OnError` on every input** (`BaseInput`): an input reports what is wrong with its value, and null when nothing is; whoever holds it shows it. `InputGroupPath` shows it where form errors go. The default export folder is not reported missing, since the first
  export makes it.
- **Group overview.** A list instead of cards: a header (select all, counts, and a menu with Add group, Import groups, Export all groups) and one sortable row per group with a checkbox and its own menu. A right-click on one of several ticked rows offers
  Export, Clone and Delete for all of them.
- **Several groups at once.** Import takes any number of files and skips what is not a group. Export asks for a folder and writes one file per group, numbering equal names.
- A group imported into a filter that already has it comes in as a copy with new IDs.
- `RowSelection` and `SelectionTarget` moved from the media player to `Noxy.NET.Shared`.
- **A page for each block.** The page of a group is its header and its list of blocks; a block opens on a page of its own, with a wide preview above the tabs. In the sidebar, what you are already on leads up one level: the open block to its group, and the open
  group to the overview. The back button is gone. Both lists have a + button in their header.
- **Settings have a page of their own**, not a place in the right sidebar: paths that are always on screen are distracting. The link is at the bottom of the left sidebar, and clicking it again leads back to the overview. The right sidebar holds only the
  colors.
