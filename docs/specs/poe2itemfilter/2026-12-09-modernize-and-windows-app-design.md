# Magpie (Noxy.NET.PoE2ItemFilter): modernize and ship as a Windows app

Date: 2026-12-09. Status: step 1 built (restructure and Windows host); step 2 (desktop UI pass) built, see `2026-12-09-desktop-ui-design.md`; step 3 (game-data database) built, see `2026-12-10-game-database-design.md`.

## Intent

Magpie (called LewdFilter until 2026-12-09) is an editor for Path of Exile 2 loot filters. It started as a quick Blazor WebAssembly page. Its code and UI were written fast and are below the standard the media player now sets. The goal of this work is to bring
it to that standard and turn it into a Windows desktop app that ships as an `.exe`, because a browser page is a poor way to ship a tool that reads and writes files on the user's machine.

This spec covers the first two steps of a larger roadmap, designed together because they touch the same code:

1. Modernize the code and add the Windows host.
2. A desktop UI pass over the existing screens.

## Roadmap (context, not in scope here)

Each later step gets its own spec.

3. **Game-data database.** A SQLite database (EF Core migrations, as in the media player) holding the base-type catalog. A new game version is a migration. Items the game removes are marked deprecated, not deleted, with an optional "replaced by" link, and the
   editor shows them clearly. Templates and filters reference catalog entries by stable ID. The catalog is a table of "terms" with a type, so later term kinds (unique items, conditions) fit without a redesign.
4. **File management and the templates library.** A templates folder, a filters folder, saving the compiled `.filter` straight into the Path of Exile 2 folder, autosave, readable JSON without `$id`/`$values` noise. Templates and filters are the user's own data
   and stay plain files.
5. **Presets.** Shortcuts such as "all uniques on this base type". An idea to keep in mind, not planned work. The coming game patch changes some base types, which step 3's deprecate-and-replace mechanism is meant to survive.

## Goals

- A `.exe` the user can run on Windows with no browser, built from a `dotnet publish` command.
- A project structure that matches the media player's layering, so both apps read the same.
- The seam for step 3 exists now: the UI asks an interface for base types and does not know where they come from.
- Unit tests for the parts where a silent mistake does damage: the filter compiler and the reducers.
- The existing screens follow `docs/UI-GUIDE.md`, the CSS rules and the component rules in `CLAUDE.md` and memory, and feel right in a desktop window.

## Non-goals

- No database, no new file format, no templates library, no presets. Those are steps 3 to 5. The JSON save format keeps working as it does now (it is allowed to change in step 4; this repo is pre-production and keeps no compatibility).
- No browser build. The WebAssembly project is deleted.
- No Android or phone client.
- No installer, no code signing, no auto-update. Revisit when the app has users other than the author.
- The old `D:\C# Projects\LewdFilter` folder (a console generator on .NET 9) is obsolete and is not touched.

## Anti-goals

- Moving the code between projects in a way that leaves behaviour changed. The compiler's output for an existing filter must be identical before and after.
- A host project that holds logic. The Windows host owns only what is Windows-specific.
- Redesigning the data-dependent screens (the base-type picker, deprecated-item markers, the template library) now. Step 3 and 4 change what they show.

## Constraints

- .NET 10, MAUI Blazor Hybrid for the host, Fluxor for state, `Noxy.NET.Shared.UI` and `Noxy.NET.Shared.UI.Fluxor` for shared components. Changes to the shared libraries affect the media player too, so any shared change is called out and kept minimal.
- The repository's rules apply: no commits by Claude, new files are `git add`ed; one class per file by default; CSS in `*.razor.css` using variables, kebab-case class names, `::deep` chains for child components; no inline logic in Razor markup; pages only
  compose components; `EditorRequired` for required parameters; no `Async` suffix without a sync twin; outlined buttons; ask before adding a CSS variable.
- Pre-production: no fallbacks or compatibility shims.

## Approaches considered

**Structure.**

- *Domain, Presentation and a host only.* Fewest projects, but the catalog and file handling end up in the host, which is the problem the current layout has. Rejected.
- *Merge Application into Presentation.* The interfaces would then sit in a project that references Fluxor. Rejected to keep the dependency direction clear.
- *The media player's layering, trimmed to what a local single-user app needs.* Chosen (decided with the author).

**Host.** MAUI Blazor Hybrid, as the media player's `WindowsApp` already is, so the existing Razor UI keeps running in a WebView and the shared libraries keep working. A WPF/WinUI rewrite would discard the UI. Chosen: MAUI Blazor Hybrid (an inherited decision,
not new).

## Design

### Projects

```
Noxy.NET.PoE2ItemFilter.Domain        filter, group, block, rule, color, enums, FilterCompiler
                              (pure: no I/O, no UI). net10.0
Noxy.NET.PoE2ItemFilter.Application   interfaces and use cases: IBaseTypeCatalog, IFilterStore,
                              IFileDialogs, ...   References Domain. net10.0
Noxy.NET.PoE2ItemFilter.Persistence   implements IBaseTypeCatalog. In this step it holds the
                              existing base-type constants. Step 3 replaces its body with
                              SQLite + EF migrations. net10.0
Noxy.NET.PoE2ItemFilter.Storage       implements IFilterStore: reads and writes the filter JSON and
                              the compiled .filter file. Step 4 grows it. net10.0
Noxy.NET.PoE2ItemFilter.Presentation  Fluxor state, reducers, effects. No Razor, no JS. net10.0
Noxy.NET.PoE2ItemFilter.WindowsApp    MAUI Blazor Hybrid host. Razor components, pages, wwwroot,
                              native file pickers. net10.0-windows10.0.19041.0,
                              WindowsPackageType=None
```

Dependencies: `WindowsApp` → `Presentation` → `Application` → `Domain`; `Persistence` and `Storage` reference `Application` and are wired up in the host's `MauiProgram`. A Magpie section in the existing `Noxy.NET.Test.UnitTest` (or a new test project, the
builder's call) covers Domain, Application services and Presentation.

The current WebAssembly project (`Noxy.NET.LewdFilter/LewdFilter.Presentation`) is removed from the solution and deleted, and the new projects are added to `Noxy.NET.sln`.

### Name

The app is renamed from LewdFilter to **Magpie** (decided with the author: the old name was a pun that could give the wrong impression on GitHub). Magpie is also the name of an unrelated Windows upscaler; that is accepted, because the app is released through
the author's own GitHub. The code and the repo folders carry a descriptive name instead, `PoE2ItemFilter`, so the code stays findable under what it does and the app name stays short. The name is applied as part of the restructure, not afterwards:

- The folder `Noxy.NET.LewdFilter/` becomes `Noxy.NET.PoE2ItemFilter/`; its projects are the six above, named `Noxy.NET.PoE2ItemFilter.<Layer>` with namespaces `Noxy.NET.PoE2ItemFilter.<Layer>.*`, like the media player's `Noxy.NET.MediaPlayer.<Layer>` (the
  layered naming is Claude's call, to match the media player).
- The app is called **Magpie** wherever a user sees it: the window title, page titles, `ApplicationTitle`, and the `.exe` (`Magpie.exe`, set through the host's `AssemblyName`). The host's `ApplicationId` is `com.noxy.net.poe2itemfilter` (unused on Windows,
  kept in the host's style).
- The `Noxy.NET.sln` solution folder `LewdFilter` becomes `PoE2ItemFilter`; the spec folder is `docs/specs/poe2itemfilter/`; `CLAUDE.md` lists `poe2itemfilter` instead of `lewdfilter`.
- The user's data folder `Data/LewdFilter` (git-ignored, outside the code) is left as it is; the author renames it when they like.
- The old `D:\C# Projects\LewdFilter` copy is not touched (see Non-goals).
- The README gets a short "not affiliated with Grinding Gear Games" line when the repo is made public.

### What moves where

- `Domain/Models`, `Domain/Enums`, `Domain/Abstractions`: stay in Domain.
- `FilterCompilerService`: stays in Domain as a pure class (builder may rename it to `FilterCompiler`; it is not a service with state).
- `Domain/Constants/*BaseTypeConstants.cs` and `BaseTypeConstants`: move to Persistence, behind `IBaseTypeCatalog`.
- `FilterStorageService` (JSON): moves to Storage behind `IFilterStore`.
- `Features/*` (Fluxor state, reducers, effects): move to Presentation. Effects stop calling `IJSRuntime`; they call `IFileDialogs` / `IFilterStore`.
- `Components`, `Pages`, `App`, `wwwroot`: move to WindowsApp.
- `download.js`, the `HttpClient` registration, the WASM `index.html` scripts and `ReduxDevTools`: removed.

### Files

Export and import go through native Windows dialogs behind `IFileDialogs` (open, save, pick folder, open folder in Explorer), implemented in `WindowsApp/Services`, as the media player's `FileSaver` and pickers do. Behaviour matches today: export filter JSON,
export compiled `.filter`, export a group, import a filter, import a group. Remembering locations and writing into the game folder is step 4.

### Fonts and assets

`index.html` currently loads Material Symbols from the Google CDN. A desktop app must work offline, so the icon fonts are bundled into `wwwroot` and referenced locally. The Fontin fonts already ship locally.

### Shipping

`dotnet publish -c Release -r win-x64 --self-contained` produces a folder containing the `.exe`. The spec for step 1 includes the exact command and a short note on running it. A single-file or installer form is a later decision.

### Tests

- `FilterCompiler`: a set of filters (built in code, plus the example group files in `Data/LewdFilter`) compile to expected text. This is the guard for "output unchanged by the move".
- Reducers: group, block and rule add/edit/remove/reorder, import merge (colour merge by ID), export.
- CSS: the same rule check the media player has (no literal values, no undefined variables), if it can be shared; otherwise a Magpie copy.

### Desktop UI pass (step 2)

Applied to the existing screens only: the dashboard header, group list and group editor, block list and block editor, rule editors, colour editor, base-type picker layout (not its data). Work items:

- Replace home-made components with the shared ones from `Noxy.NET.Shared.UI` wherever an equivalent exists; remove duplicates left from the first version.
- A desktop layout: window-sized panels, a sensible minimum window size, remembered window size and position (the media player's `WindowStateKeeper` is the model), no mobile breakpoints that no longer apply.
- Keyboard use: tab order, Enter and Escape in dialogs, a few hotkeys (save, export) through the hotkey input from the shared library.
- Fixed row heights, one checkbox style, outlined buttons, theming through `variables.css`, all per the guide.
- Each screen is reviewed against `docs/UI-GUIDE.md`, and the guide is updated for Magpie or a Magpie section is added.

## Calls made while writing (Claude's, open to change)

- **Baseline first.** Before anything moves, the first task of plan 1 snapshots the current compiler's output (golden files) for the example group files in `Data/LewdFilter` and a few filters built in code. The tests compare against those snapshots, so "output
  unchanged" is checked against the old code, not the new.
- **`WindowStateKeeper`** moves to a new shared library, `Noxy.NET.Shared.Windows` (own spec, `docs/specs/shared/2026-12-09-shared-windows-design.md`), and Magpie references it. That spec and the rename spec (`2026-12-09-shared-rename-design.md`) are done
  before this one, so LewdFilter is built against the final shared project names (`Noxy.NET.Shared.UI`, `Noxy.NET.Shared.UI.Fluxor`).
- **Losing work (agreed with the author).** While editing, the open filter is saved quietly, a moment after each change, as a recovery file in the app's data folder, through `IFilterStore` in `Noxy.NET.PoE2ItemFilter.Storage`. On start, if a recovery file
  exists (it is removed after a successful JSON export, or on Restore or Discard, so one that is left is unsaved work), the app offers to restore it. Only the latest recovery copy is kept. This replaces a "discard changes?" prompt. The recent-filters list
  stays in step 4.
- **CSS rule check.** A Magpie copy of the media player's check, not a shared extraction, so no shared library changes.
- **Icons.** The media player host already bundles `MaterialSymbolsOutlined.woff2` locally. Magpie does the same, and the builder checks which of the Outlined, Rounded and Sharp variants the UI really uses and bundles only those. Outlined is the default.

## Left to the builder

- Namespaces inside each project, following the project names above.
- Whether the tests are a new project or a section of the existing one.
- Which components are replaced by shared ones, and which stay as Magpie-specific.
- The order of the work. A suggested split into two plans: (1) structure, host, files, tests, publish; (2) the UI pass.
- Interface names and shapes in `Application`, within the layering above.

## Built

Step 1, 2026-12-09.

- Projects `Noxy.NET.PoE2ItemFilter.{Domain,Application,Persistence,Storage,Presentation,WindowsApp}`; the WASM site is gone. The shared libraries moved into `Shared/` at the repo root.
- Compiler output is pinned by golden files (`Noxy.NET.Test.UnitTest/PoE2ItemFilter/Golden`, regenerate with `UPDATE_GOLDEN=1`); reducers, effects, store, scheduler, recovery and catalog have tests.
- Recovery: `FilterRecoveryWatcher` writes `recovery/recovery.json` a second after the last change; export deletes it; `RecoveryOffer` in `MainLayout` offers Restore or Discard at start. `RecoveryRestoreAction` carries the copy (Fluxor runs reducers before
  effects).
- `Magpie.exe` via `AssemblyName`; the host stores `RootNamespace` as assembly metadata so `JSRuntimeExtensions.GetComponentPath` finds component scripts. `Shared.Windows` sets `RuntimeIdentifiers` `win-x64` so a self-contained publish finds its `.pri`.
  Publish command is in the project README.
- Icons are a local font (no network). Window position is kept by `WindowStateKeeper` in preferences.

Pinned oddities, not changed: exporting an unknown group exports a default group; `SanitizeFileName` drops spaces; group merge matches colours by value, not ID.

Not verified by running the app: file dialogs, the recovery offer, icons. Remaining: step 2 (desktop UI pass), then steps 3 to 5.
