# Rename the shared UI libraries to the `Noxy.NET.Shared.*` family

Date: 2026-12-09. Status: built.

## Intent

The shared UI components now all live in one library, so the `Noxy.NET.UI` container folder with `UI.Shared` inside no longer describes the layout. The shared libraries become one family next to the existing `Noxy.NET.Shared`, so a reader sees at once what is
shared and what kind it is. A new `Noxy.NET.Shared.Windows` joins the family in its own spec (`2026-12-09-shared-windows-design.md`).

## Goals

| Today                                   | After                       |
|-----------------------------------------|-----------------------------|
| `Noxy.NET.UI/Noxy.NET.UI.Shared`        | `Noxy.NET.Shared.UI`        |
| `Noxy.NET.UI/Noxy.NET.UI.Shared.Fluxor` | `Noxy.NET.Shared.UI.Fluxor` |
| `Noxy.NET.Shared`                       | unchanged                   |

- Folders, project files, assembly names and namespaces all agree: root namespace `Noxy.NET.Shared.UI` (was `Noxy.NET.UI`) for both UI libraries, so `Noxy.NET.UI.Enums` becomes `Noxy.NET.Shared.UI.Enums`, and so on.
- The `Noxy.NET.UI/` container folder is removed. The two projects sit at the repo root beside `Noxy.NET.Shared/`.
- Nothing behaves differently. The solution builds and every existing test passes before and after.

## Non-goals

- No component is renamed, moved between the two libraries, or changed.
- No compatibility aliases or type forwarders (pre-production, no compat).
- The stale title in the library README (`Noxy.NET.UI.Common`) is corrected to the new name as part of the rename; no other README work.

## Scope found (2026-12-09)

- 23 files mention the project name `Noxy.NET.UI.Shared`: `.csproj` files of the media player (Maui, WindowsApp, AndroidApp), LewdFilter, the unit tests, `Noxy.NET.sln`, markdown, `CLAUDE.md`.
- 108 `.cs` and `.razor` files (242 lines) mention the namespace `Noxy.NET.UI`: the shared libraries themselves, the media player, LewdFilter and the tests. (The entity-management projects in this repo do not reference the shared UI libraries.)
- Both libraries set `RootNamespace` to `Noxy.NET.UI`; `Noxy.NET.Shared` sets `Noxy.NET`.

## Design

1. `git mv` the two project folders to the repo root, then rename the folders' `.csproj` files and the inner `Noxy.NET.UI.Shared*` names.
2. Update `RootNamespace` in both projects to `Noxy.NET.Shared.UI`.
3. Replace `Noxy.NET.UI` with `Noxy.NET.Shared.UI` in namespaces, `using` lines, `_Imports.razor` files and any string that names a namespace (including embedded-resource and static-asset paths such as `_content/Noxy.NET.UI.Shared/...`, which follow the
   assembly name and must be found with a search, not assumed). Care with `Noxy.NET.UI.Shared.Fluxor`, which becomes `Noxy.NET.Shared.UI.Fluxor`: do the longer name first.
4. Update every `ProjectReference`, `Noxy.NET.sln` (project names, paths, the `UI` solution folder if present), the `.slnLaunch.user` and `.DotSettings` files that name the projects, `CLAUDE.md` and the README.
5. Build the whole solution and run the unit tests. Search for any remaining `Noxy.NET.UI` and `UI.Shared` and explain each hit that is left.

## Constraints

- Mechanical only: if a change is not a rename, it is out of scope.
- Claude does not commit. New and moved files are `git add`ed.
- The MAUI apps (Windows and Android) also use the shared static web assets; a built Windows app must still find the shared CSS and fonts under the new `_content/...` path. The Android build is not run on this machine, so a search for the old path is the check
  there.

## Left to the builder

- Whether to do the replace with a script or the IDE's refactoring; the result is what counts.
- How to split the work into commits (the author commits).

## Built

Done 2026-12-09. Both libraries are `Noxy.NET.Shared.UI` and `Noxy.NET.Shared.UI.Fluxor` at the repo root, with namespace `Noxy.NET.Shared.UI.*` (106 `.cs`/`.razor` files plus two fixtures edited by hand). Two rule-test fixtures found the shared folders by
path string; they now use the new folder names, and `SharedUiFolderTest` fails if they ever find nothing again. The unit tests went from 4569 to 4571 (the two new ones), all passing; the Windows host and LewdFilter build with 0 warnings. The `UI` solution
folder in `Noxy.NET.sln` was kept for the two projects. The Android build was not run (checked by search only).
