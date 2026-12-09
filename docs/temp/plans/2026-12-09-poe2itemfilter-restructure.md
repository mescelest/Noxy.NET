# Magpie (Noxy.NET.PoE2ItemFilter) restructure Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the Blazor WebAssembly LewdFilter into Magpie: a layered `Noxy.NET.PoE2ItemFilter.*` solution with a MAUI Blazor Hybrid Windows host that publishes as `Magpie.exe`, native file dialogs, a recovery copy of the open filter, and unit tests on the compiler, storage and state, with the compiler's output unchanged.

**Architecture:** Mechanical rename first (folder, projects, namespaces) with the compiler pinned by golden files taken from the old code. Then the new layers are carved out one at a time (Application interfaces, Persistence catalog, Storage files, Presentation state), each building and testing green, and last the Windows host takes the Razor UI and the native services and the WASM project goes away.

**Tech Stack:** .NET 10, MAUI Blazor Hybrid (Windows, unpackaged), Fluxor 6.11, `Noxy.NET.Shared.UI`, `Noxy.NET.Shared.UI.Fluxor`, `Noxy.NET.Shared.Windows`, xunit v3.

**Spec:** `docs/specs/poe2itemfilter/2026-12-09-modernize-and-windows-app-design.md` (this plan is its "step 1"; the desktop UI pass, "step 2", is a separate plan written after this one is built).

## Global Constraints

- Names: folder `Noxy.NET.PoE2ItemFilter/`; projects `Noxy.NET.PoE2ItemFilter.{Domain,Application,Persistence,Storage,Presentation,WindowsApp}`; namespaces `Noxy.NET.PoE2ItemFilter.<Layer>.*`. The user-facing app name is **Magpie** (window title, page titles, `ApplicationTitle`); the shipped file is `Magpie.exe` (host `AssemblyName` `Magpie`), the same way the media player's host now ships `NoxyPlayer.exe` (its `AssemblyName` is `NoxyPlayer`; done 2026-12-09, its `index.html` links `NoxyPlayer.styles.css`).
- Dependencies: `WindowsApp` → `Presentation` → `Application` → `Domain`; `Persistence` and `Storage` reference `Application` and are wired in the host's `MauiProgram`. `Domain`, `Application`, `Persistence`, `Storage`, `Presentation` are plain `net10.0`; only `WindowsApp` is `net10.0-windows10.0.19041.0`, `WindowsPackageType` `None`, `UseMaui` true, `MauiVersion` `10.0.130`, `SupportedOSPlatformVersion` `10.0.17763.0`.
- The compiler's output for an existing filter is identical before and after: pinned by golden files (Task 1).
- Ruling made while planning: the spec's "recovery file newer than the last real save" is realised as "the recovery file is deleted after a successful JSON export, or on Restore or Discard", so a file that exists at start is by definition unsaved work; no timestamps are compared (`SavedAt` is only shown to the user).
- Stored JSON format may stay as it is (pre-production, no compatibility kept); `ReferenceHandler.Preserve` stays for now (it changes in step 4).
- Repository rules: never commit (`git add`; `git mv` for moves); no `rm` in commands: name any file or folder to delete to the user first, as its own step; one class per file by default (related Fluxor state records may share); lowercase kebab-case CSS classes, `::deep` for child-component classes, no inline logic in Razor markup, pages only compose components, `EditorRequired` for required parameters, no `Async` suffix without a sync twin, outlined buttons, no new CSS variable without asking, mediaplayer-only wording rules do not apply here.
- The existing Razor UI moves as it is; restyling is step 2. Nothing in this plan changes how a screen looks, except that the app loads its icon font locally and says Magpie.
- Running tests: `dotnet test` is refused on .NET 10; run `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest` (4572 tests pass at the start of this plan); `-- -class "*SomeTest"` filters. `dotnet --version` is 11.0.100 here: tests run fine; the MAUI Windows build needs SDK 10: run `dotnet build` from the scratchpad folder `sdk10` (holds `global.json` pinning 10.0.404) with an absolute csproj path, `-f net10.0-windows10.0.19041.0` and `-p:OutDir=<scratchpad>\<name>\`. Do not add a `global.json` to the repo. Build the plain libraries with the same SDK 10 command without `-f`.
- The GUI cannot be driven from the CLI: Razor, CSS, dialogs and the window are compile-checked, then listed for the user to check by hand (Task 7).
- `Data/*` is git-ignored: tests must not read from `Data/`. Task 1 copies the example files into the test project as committed resources.

## Review Focus

- The compiler's text changes silently when a rule type is touched while moving code: Task 1's golden files pin it for the real example groups, and a block of each rule kind present in `FilterRule`.
- A corrupt, empty or half-written recovery file must never stop the app from starting: Task 4 tests `ReadRecovery` on garbage and on an empty file (returns null).
- Cancelling an open or save dialog must change nothing and raise no error (Task 5 effect tests with a fake `IFileDialogs` that returns null/false).
- A file name from a filter or group name containing characters Windows refuses (`: * ? " < > | / \`) must still save (existing `SanitizeFileName`; Task 5 test).
- The recovery copy must not be deleted while the user is declining or ignoring the restore offer; it goes only after a JSON export succeeds, or an explicit restore or discard (Task 5).
- The window must start offline: no network font or script at start (Task 6 search for `https://` in `wwwroot` and `.razor`).

---

### Task 1: Golden files for the compiler, taken from the old code

**Files:**
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/Resources/` with copies of `Data/LewdFilter/MyFilter.Uniques.json`, `MyFilter.Currency.json`, `MyFilter.Essences.json` and `MyFilter.LiquidEmotions.json`
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/FilterCompilerTest.cs`
- Create: `.../PoE2ItemFilter/Golden/` (one `.filter` file per case, written by the first run)
- Modify: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/Noxy.NET.Test.UnitTest.csproj` (reference `Noxy.NET.LewdFilter/LewdFilter.Domain/LewdFilter.Domain.csproj` for now; embed or copy `Resources/**` and `Golden/**` to the output)

**Interfaces:**
- Produces: `FilterCompilerTest` cases, each building a `Filter` from a group export file (`FilterStorageService.DeserializeGroupImport`, then a `Filter` whose `GroupList` is the file's group and whose `CustomColorCollection` holds the file's colors per type) and comparing `FilterCompilerService.Compile(filter)` to its golden text. Task 2 renames the types these tests use; the cases and the golden text stay.

- [ ] **Step 1: Copy the four example files into `Resources/`** (`git add` them; they are the author's own filter data and stay in the repo only as test input).
- [ ] **Step 2: Write `FilterCompilerTest`.** One `[Fact]` per resource file named `Compile_<Name>_MatchesGolden`, plus `Compile_EveryRuleKind_MatchesGolden`: a filter built in code with one block holding a rule of every concrete `FilterRule` kind in `LewdFilter.Domain/Models` (colour, font size, int comparator, rarity comparator, minimap icon, beam effect, and any other kind the folder holds), a `Hide` block and a `Show` block with `ClassList`/`BaseTypeList` set, so every branch of `FilterCompilerService.Compile` is in one golden. A helper `AssertGolden(string name, string actual)`: if environment variable `UPDATE_GOLDEN` is `1`, writes `Golden/<name>.filter` (LF line endings) in the source folder (found by walking up from `AppContext.BaseDirectory` to the solution folder, as `StyleFileFixture.RepositoryRoot` does) and passes; otherwise asserts equal to the stored file and fails with a clear message if it is missing.
- [ ] **Step 3: Generate the goldens from the OLD code.** Run with `UPDATE_GOLDEN=1`: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*FilterCompilerTest"`. Expected: all pass and the golden files exist. Read one golden file and check it looks like a real filter (`Show`/`Hide`, indented rule lines).
- [ ] **Step 4: Run again without the variable.** Expected: all pass (the test really compares). Then change one character in a golden file, run, expect FAIL, and revert the change.
- [ ] **Step 5: Run the whole suite.** Expected: 4572 plus the new tests, all passing. Stage.

### Task 2: Rename folder, projects and namespaces

**Files:**
- Move (`git mv`): `Noxy.NET.LewdFilter` → `Noxy.NET.PoE2ItemFilter`; inside it `LewdFilter.Domain` → `Noxy.NET.PoE2ItemFilter.Domain` (and its csproj), `LewdFilter.Presentation` → `Noxy.NET.PoE2ItemFilter.WebAssemblyLegacy` (temporary name; Task 6 deletes it)
- Modify: every `.cs` and `.razor` file under them, the two csproj files, `Noxy.NET.sln`, `Noxy.NET.Test.UnitTest.csproj`, `docs/UI-GUIDE.md` only if it names LewdFilter (it does not)

**Interfaces:**
- Produces: namespaces `Noxy.NET.PoE2ItemFilter.Domain.*` (was `LewdFilter.Domain.*`) and `Noxy.NET.PoE2ItemFilter.WebAssemblyLegacy.*` (was `LewdFilter.Presentation.*`, temporary). Later tasks use `Noxy.NET.PoE2ItemFilter.Domain.Models.Filter`, `FilterGroup`, `FilterBlock`, `FilterRule`, `FilterColor`, `FilterGroupExport`, `FilterColorExport`, and `Domain.Services.FilterCompilerService` / `FilterStorageService` as they stand.

- [ ] **Step 1: Replace in `.cs`/`.razor`/`.csproj`/`.sln`, longest first:** `LewdFilter.Presentation` → `Noxy.NET.PoE2ItemFilter.WebAssemblyLegacy`; `LewdFilter.Domain` → `Noxy.NET.PoE2ItemFilter.Domain`; `Noxy.NET.LewdFilter` (folder in paths) → `Noxy.NET.PoE2ItemFilter`; the solution folder named `LewdFilter` → `PoE2ItemFilter`. Use `sed -i` over `git ls-files`; check `_Imports.razor` and `index.html` (`LewdFilter.Presentation.styles.css` becomes the new project's styles bundle name).
- [ ] **Step 2: `git mv` the folders and csproj files** as above, update the `ProjectReference` paths (the legacy project's reference to Domain, the test project's), and `Noxy.NET.sln` project names and paths (keep GUIDs).
- [ ] **Step 3: Page title.** In the legacy project the `<PageTitle>Dashboard - LewdFilter</PageTitle>` and `<title>` become `Magpie`.
- [ ] **Step 4: Build** the legacy project and the Domain project (SDK 10 command) and **run the whole suite.** Expected: 0 errors; tests all pass including the goldens (this is the proof that the rename did not change the compiler).
- [ ] **Step 5: Search.** `git grep -n -i "lewd" -- ':!docs'` returns nothing except `Data/LewdFilter` mentions if any. Stage.

### Task 3: Application interfaces and the Persistence catalog

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.Application/Noxy.NET.PoE2ItemFilter.Application.csproj`, `Interfaces/IBaseTypeCatalog.cs`, `Interfaces/IFilterStore.cs`, `Interfaces/IFileDialogs.cs`, `Models/RecoveryCopy.cs`
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.Persistence/Noxy.NET.PoE2ItemFilter.Persistence.csproj`, `BaseTypeCatalog.cs`
- Move (`git mv`): `Domain/Constants/*.cs` (the eleven `*BaseTypeConstants.cs` files and `BaseTypeConstants.cs`) → `Persistence/Constants/`, namespace `Noxy.NET.PoE2ItemFilter.Persistence.Constants`
- Modify: `Noxy.NET.sln`, `Noxy.NET.Test.UnitTest.csproj`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/BaseTypeCatalogTest.cs`

**Interfaces:**
- Produces, in `Noxy.NET.PoE2ItemFilter.Application.Interfaces`:
  - `interface IBaseTypeCatalog { IReadOnlyDictionary<string, IReadOnlyList<string>> BaseTypes { get; } }` — the groups the picker offers, keyed by their display name, as `BaseTypeConstants.BaseTypes` is today.
  - `interface IFilterStore` with `string SerializeFilter(Filter filter)`, `Filter? DeserializeFilter(string json)`, `string SerializeGroup(FilterGroupExport package)`, `FilterGroupExport? DeserializeGroup(string json)`, `Task WriteRecovery(Filter filter)`, `Task<RecoveryCopy?> ReadRecovery()`, `Task DeleteRecovery()`.
  - `sealed record RecoveryCopy(Filter Filter, DateTimeOffset SavedAt)` in `Application.Models`.
  - `interface IFileDialogs { Task<string?> OpenText(string title, string extension); Task<bool> SaveText(string suggestedName, string extension, string content); }` — `OpenText` returns the file's text, or null if the user cancelled; `SaveText` returns false if the user cancelled. `extension` has no leading dot.
- Produces in Persistence: `class BaseTypeCatalog : IBaseTypeCatalog` returning `BaseTypeConstants.BaseTypes`.

- [ ] **Step 1: Write `BaseTypeCatalogTest` first** (it fails to compile until the projects exist): `BaseTypes_HasTheSameGroupsAsBefore` asserts the dictionary has the group keys and per-group item counts recorded now from the old constants. Record them before moving anything: run a small throwaway assertion print (in the scratchpad, not the repo) that lists each key and its count, and put the literal numbers in the test (for example `["Currency (Basic)"] = <n>`); plus `BaseTypes_ItemNames_AreNotEmptyOrDuplicatedWithinAGroup`.
- [ ] **Step 2: Create the two projects** (plain `net10.0`, `Nullable` and `ImplicitUsings` enabled, root namespaces as above). `Application` references `Domain`; `Persistence` references `Application`. Add both to `Noxy.NET.sln` (nested in the `PoE2ItemFilter` solution folder) and to the test project.
- [ ] **Step 3: `git mv` the constants files and fix namespaces;** the legacy project's `_Imports.razor` and the pickers that used `LewdFilter...Constants` now reference `Persistence`: add that `ProjectReference` to the legacy project so it still builds.
- [ ] **Step 4: Write the interfaces and `BaseTypeCatalog`.**
- [ ] **Step 5: Build everything, run the suite.** Expected: 0 errors; all pass including `BaseTypeCatalogTest` and the goldens. Stage.

### Task 4: Storage

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.Storage/Noxy.NET.PoE2ItemFilter.Storage.csproj`, `FilterStore.cs`, `Extensions/ServiceCollectionExtensions.cs`
- Move (`git mv`): `Domain/Services/FilterStorageService.cs`: its JSON options and four (de)serialize methods move into `FilterStore` and the old file is deleted (name it to the user as its own step before deleting)
- Modify: `Noxy.NET.sln`, `Noxy.NET.Test.UnitTest.csproj`, the Domain tests from Task 1 (they used `FilterStorageService`; they now use `FilterStore` with a temp folder)
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/PoE2ItemFilter/FilterStoreTest.cs`

**Interfaces:**
- Consumes: Task 3's `IFilterStore`, `RecoveryCopy`.
- Produces: `class FilterStore(string recoveryFolder) : IFilterStore`; the recovery file is `<recoveryFolder>/recovery.json` holding a small wrapper `{ SavedAt, Filter }` written with the same serializer options as filters; `static IServiceCollection AddFilterStore(this IServiceCollection services, string appDataFolder)` registers `IFilterStore` as a singleton using `<appDataFolder>/recovery`.

- [ ] **Step 1: Write `FilterStoreTest` first**, using a fresh temp folder per test (delete is by `Directory.Delete` in `Dispose` of a test-owned temp folder, never in the repo):
  - `SerializeFilter_ThenDeserialize_GivesTheSameFilter` using each resource file's group inside a filter, compared on compiled output (`FilterCompilerService.Compile`) and group/block counts.
  - `DeserializeGroup_ReadsTheExampleFiles` for the four resource files (group name, block count, color count > 0).
  - `WriteRecovery_ThenReadRecovery_GivesTheFilterAndATime`.
  - `ReadRecovery_ReturnsNull_WhenThereIsNoFile`, `..._WhenTheFileIsEmpty`, `..._WhenTheFileIsNotJson`, `..._WhenTheJsonIsTheWrongShape`.
  - `DeleteRecovery_RemovesTheFile_AndIsFineWhenThereIsNone`.
  - `WriteRecovery_ReplacesAnEarlierCopy_AndLeavesNoTempFile` (the write goes to a temp file in the same folder and is moved over, so a crash mid-write cannot leave half a file).
- [ ] **Step 2: Run, expect failures** (compile errors then red).
- [ ] **Step 3: Implement `FilterStore`.** `ReadRecovery` catches `JsonException`, `IOException` and returns null; it never throws for a bad file. `WriteRecovery` creates the folder if missing.
- [ ] **Step 4: Run the suite.** Expected: all pass. Stage.

### Task 5: Presentation (state, effects, recovery)

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.Presentation/Noxy.NET.PoE2ItemFilter.Presentation.csproj` (plain `net10.0`; packages `Fluxor` 6.11.0 and what the effects need; references `Application`, `Domain`, `Noxy.NET.Shared`, and `Noxy.NET.Shared.UI.Fluxor` only if the state code uses it)
- Move (`git mv`) from the legacy project: `Features/FilterFeatureState.cs`, `FilterFeatureReducers.cs`, `FilterFeatureEffects.cs` → `Presentation/Features/`
- Create: `Presentation/Services/RecoveryScheduler.cs`, `Presentation/Features/FilterRecoveryState.cs` (state and actions for the restore offer), `Presentation/ServiceCollectionExtensions.cs`
- Modify: `Noxy.NET.sln`, `Noxy.NET.Test.UnitTest.csproj`, the legacy project (references Presentation until Task 6)
- Test: `.../PoE2ItemFilter/FilterFeatureReducersTest.cs`, `FilterFeatureEffectsTest.cs`, `RecoverySchedulerTest.cs`, `FilterRecoveryTest.cs`

**Interfaces:**
- Consumes: Task 3's `IFileDialogs`, `IFilterStore`, `RecoveryCopy`; `FilterCompilerService`.
- Produces:
  - Effects class `FilterFeatureEffects(FilterCompilerService compiler, IFilterStore store, IFileDialogs dialogs, IState<FilterFeatureState> state, IDispatcher dispatcher)`: same actions as today. `ExportFilterAction` → `dialogs.SaveText("<name>", "json", store.SerializeFilter(filter))`, and on `true` also `store.DeleteRecovery()`; `SaveFilterAction` (the compiled `.filter`) → `dialogs.SaveText("<name>", "filter", compiler.Compile(filter))`, no recovery change; `ExportGroupAction` → `SaveText("<filter>.<group>", "json", store.SerializeGroup(package))`; `ImportFilterAction` and `ImportGroupAction` no longer carry file content: they are `record ImportFilterAction;` and `record ImportGroupAction;` and the effect calls `dialogs.OpenText(title, "json")`, ignoring null and whitespace, then dispatches the same success/merge actions as today. File names use the existing `SanitizeFileName`, with the defaults `"filter"` and `"group"`.
  - `sealed class RecoveryScheduler(Func<Filter, Task> write, TimeSpan delay, TimeProvider timeProvider) : IDisposable` with `void Notify(Filter filter)`: after `delay` of quiet, calls `write` once with the latest filter; later notifications restart the wait; exceptions from `write` are swallowed (a failed recovery write must not break editing).
  - `FilterRecoveryState` (`[FeatureState]` record): `RecoveryCopy? Offer`. Actions in one file: `RecoveryCheckAction` (effect: `store.ReadRecovery()`, dispatch `RecoveryFoundAction(RecoveryCopy)` when not null), `RecoveryFoundAction(RecoveryCopy Copy)` (reducer: sets `Offer`), `RecoveryRestoreAction` (effect: dispatches `ImportFilterSuccessAction(offer.Filter)`, then `DeleteRecovery`, reducer clears `Offer`), `RecoveryDiscardAction` (effect: `DeleteRecovery`; reducer clears `Offer`).
  - A service `FilterRecoveryWatcher` (singleton, started by the host after the store initialises) that subscribes to `IState<FilterFeatureState>.StateChanged` and calls `RecoveryScheduler.Notify(state.Filter)` when the `Filter` reference changed and no restore offer is pending; the scheduler's `write` is `store.WriteRecovery`; delay `TimeSpan.FromSeconds(1)`. While `FilterRecoveryState.Offer` is not null the watcher does not write (so the offered copy is not overwritten by the empty default filter).
  - `static IServiceCollection AddPoE2ItemFilterPresentation(this IServiceCollection services)`: registers `FilterCompilerService`, `FilterRecoveryWatcher`, `TimeProvider.System`.

- [ ] **Step 1: Write the reducer tests first** (`FilterFeatureReducersTest`): for group, block and rule each: set (add and replace by `ID`), remove, clone (new `ID`s, same content, inserted after the original), move to index (and an out-of-range index leaves the list unchanged); `SetColorAction`/`RemoveColorAction`; `MergeGroupAndColorsAction` (an incoming colour with an `ID` already present is not duplicated; a new colour is added under its type; the group's rules keep pointing at colours by `ID`); `ImportFilterSuccessAction` replaces the filter. Derive each expectation from the current reducer code first (read `FilterFeatureReducers.cs`), so the tests pin today's behaviour; a case where today's behaviour looks like a bug is written as the behaviour that exists and listed in the ledger, not changed here.
- [ ] **Step 2: Write the effect tests** (`FilterFeatureEffectsTest`) with fakes for `IFileDialogs` and `IFilterStore`: export filter calls `SaveText` with name `MyFilter` (and a sanitized name for `"a:b*c"`), extension `json`, content equal to `store.SerializeFilter`; a `false` result (cancelled) does not delete the recovery copy and dispatches no success action that mutates state; a `true` result deletes it; compiled save uses extension `filter` and `compiler.Compile` output and never touches recovery; import with `null` or whitespace changes nothing and does not throw; import filter with valid JSON dispatches `ImportFilterSuccessAction`; import group dispatches `MergeGroupAndColorsAction`.
- [ ] **Step 3: Write `RecoverySchedulerTest`** with a controllable `TimeProvider` (a small fake in the test project, or `Microsoft.Extensions.Time.Testing.FakeTimeProvider` if that package is already referenced): one `Notify` then time passes → `write` called once with that filter; three `Notify` within the delay → one write with the last filter; `write` throwing does not throw out of the timer callback; `Dispose` stops a pending write.
- [ ] **Step 4: Write `FilterRecoveryTest`**: found copy sets `Offer`; restore replaces the filter and clears the offer and deletes the file; discard clears the offer and deletes the file; check with no file leaves `Offer` null.
- [ ] **Step 5: Create the project, `git mv` the three feature files, adapt `FilterFeatureEffects` to the interfaces above** (remove `IJSRuntime`, `download.js` usage, `Encoding`, `DotNetStreamReference`), implement the scheduler, recovery state and watcher.
- [ ] **Step 6: Build the plain libraries and the tests, then run the suite.** Expected: 0 errors in `Domain`, `Application`, `Persistence`, `Storage`, `Presentation` and the test project; all tests pass. The legacy WebAssembly project no longer builds after this task (its Razor still dispatches the old content-carrying import actions and uses `InputFile`, and its feature files have moved); that is intended, Task 6 finishes it, and it is not built here. Stage.

### Task 6: The Windows host

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp/` containing `Noxy.NET.PoE2ItemFilter.WindowsApp.csproj`, `App.xaml`, `App.xaml.cs`, `MainPage.xaml`, `MainPage.xaml.cs`, `MauiProgram.cs`, `Platforms/Windows/{App.xaml,App.xaml.cs,Package.appxmanifest,app.manifest}`, `Services/FileDialogs.cs`, `Services/DevicePreferenceWindowPlacementStorage.cs` (or a simpler preference-backed storage), `Resources/` (app icon and splash as the media player's host has them, with Magpie's own icon taken from the legacy `icon-192.png`)
- Move (`git mv`) from the legacy project: `App/*`, `Components/*`, `Pages/*`, `_Imports.razor`, `wwwroot/css/*`, `wwwroot/fonts/*`, `wwwroot/itembg.png`, `wwwroot/index.html`
- Modify: `Components/Compositions/DashboardHeader.razor` (the two `InputFile` import controls become buttons dispatching `ImportGroupAction` and `ImportFilterAction`; the "Compile & Download" label becomes "Compile and save"; the two `OnFileImport*Change` methods go), the recovery offer UI (a dialog or banner component `RecoveryOffer.razor` shown from `MainLayout` when `FilterRecoveryState.Offer` is not null, with Restore and Discard buttons dispatching `RecoveryRestoreAction` and `RecoveryDiscardAction`, text including `SavedAt` in local time)
- Modify: `Noxy.NET.sln`, `Noxy.NET.Test.UnitTest.csproj` only if tests reach the host (they do not)
- Delete (names to the user first, as their own step): the whole legacy project folder `Noxy.NET.PoE2ItemFilter.WebAssemblyLegacy` after everything above is moved out of it (its `Program.cs`, `wwwroot/js/download.js`, `Pages/NotFound` if not moved, csproj, `obj`/`bin`), and its entry in `Noxy.NET.sln`

**Interfaces:**
- Consumes: Task 3 interfaces; Task 5's `AddPoE2ItemFilterPresentation`, `FilterRecoveryWatcher`, `RecoveryCheckAction`, `RecoveryRestoreAction`, `RecoveryDiscardAction`; `Noxy.NET.Shared.Windows`'s `IWindowPlacementStorage` and `AddWindowStateKeeper(int minimumWidth)`.
- Produces: `class FileDialogs : IFileDialogs` in `WindowsApp/Services`: `OpenText` uses `FilePicker.Default.PickAsync` with a `FilePickerFileType` for `.<extension>` on `DevicePlatform.WinUI` and the given title, reads the file as UTF-8, returns null when the user cancels; `SaveText` uses the WinUI `FileSavePicker` initialised with the main window handle exactly as `Noxy.NET.MediaPlayer.Maui/Services/FileSaver.cs` does (suggested name from the argument, one file type for the extension, truncating write of UTF-8 text), returns false on cancel.
- `MauiProgram.CreateMauiApp()`: `UseMauiApp<App>()`, `AddMauiBlazorWebView()`, Fluxor scanning the host and Presentation assemblies, `AddPoE2ItemFilterPresentation()`, `AddFilterStore(FileSystem.AppDataDirectory)`, `IBaseTypeCatalog` → `BaseTypeCatalog`, `IFileDialogs` → `FileDialogs`, `AddNoxyNETUICommonServices()`, `AddNoxyNETCommonServices()`, `IWindowPlacementStorage` → the storage adapter, `builder.AddWindowStateKeeper(<minimum width constant>)`; on start it resolves `FilterRecoveryWatcher` and dispatches `RecoveryCheckAction` once the store is ready.

- [ ] **Step 1: Create the host csproj** modelled on `Noxy.NET.MediaPlayer.WindowsApp.csproj` (including its `AssemblyAttribute` item that stores `$(RootNamespace)` as `AssemblyMetadata` `RootNamespace`: without it the components' script paths break, because the assembly is called Magpie and the namespace is not; see `JSRuntimeExtensions`): `Microsoft.NET.Sdk.Razor`, `net10.0-windows10.0.19041.0`, `OutputType` `Exe`, `UseMaui` true with `MauiVersion` `10.0.130`, `SingleProject` true, `EnableDefaultCssItems` false, `WarningsAsErrors` including `RZ10012`, `MauiXamlInflator` `SourceGen`, `ApplicationTitle` `Magpie`, `AssemblyName` `Magpie`, `ApplicationId` `com.noxy.net.poe2itemfilter`, `WindowsPackageType` `None`, `AllowUnsafeBlocks` true, project references to the five plain layers, `Noxy.NET.Shared.UI`, `Noxy.NET.Shared.UI.Fluxor`, `Noxy.NET.Shared.Windows`, `Noxy.NET.Shared`.
- [ ] **Step 2: `git mv` the Razor, CSS, font and image files into the host;** add the `Platforms/Windows` files, `App`, `MainPage` (a `BlazorWebView` with `HostPage="wwwroot/index.html"` and the `#app` root component, as in the media player) and `MauiProgram`. Window: `new Window(new MainPage()) { Title = "Magpie", MinimumWidth = <constant> }`; choose the minimum width (880 as the media player unless a screen needs more) as a `const int` in the host.
- [ ] **Step 3: Fix `index.html`.** The scoped-CSS bundle is named after the assembly, so the stylesheet link is `Magpie.styles.css` (check that the build produces that file). Remove the WASM bits (`<base href="/">`, the WebAssembly preload, the `downloadFileFromStream` script, the blazor script tag; use the MAUI one, `_framework/blazor.webview.js`, as the media player's `index.html` does) and replace the three Google-hosted Material Symbols stylesheets by local fonts: bundle only the variants the UI uses (search the `.razor` and `.css` files for `material-symbols-outlined`, `-rounded`, `-sharp`; default Outlined, as the media player bundles `MaterialSymbolsOutlined.woff2`) with a local `@font-face` and class in `app.css`. Search for any remaining `https://` in `wwwroot` and `.razor`: none.
- [ ] **Step 4: Write `FileDialogs`, the storage adapter and `MauiProgram`** per the Interfaces block. The placement storage uses MAUI `Preferences` under the key `"windowPlacement"` (a small `IWindowPlacementStorage` class; there is no `IDevicePreferenceStorage` in this app).
- [ ] **Step 5: Edit `DashboardHeader.razor`, add `RecoveryOffer.razor` and show it from `MainLayout`,** following the markup rules (named methods and properties, no inline logic), and check each edited component's existing CSS classes still resolve.
- [ ] **Step 6: Name the legacy project folder to the user and ask before deleting it;** then remove it from the solution and delete.
- [ ] **Step 7: Build the host** (SDK 10 command into a scratch folder). Expected: 0 errors, 0 warnings (warnings that are not new are listed). Run the whole suite. Stage.

### Task 7: Publish and verify

**Files:**
- Create: `Noxy.NET.PoE2ItemFilter/README.md` (what Magpie is, how to publish, the "not affiliated with Grinding Gear Games" line)
- Modify: `docs/specs/poe2itemfilter/2026-12-09-modernize-and-windows-app-design.md` (Status, a "Built" section)

- [ ] **Step 1: Publish.** From the `sdk10` scratch folder: `dotnet publish <abs>\Noxy.NET.PoE2ItemFilter.WindowsApp.csproj -c Release -f net10.0-windows10.0.19041.0 -r win-x64 --self-contained -p:OutDir=... ` into `<scratchpad>\publish\` (use `-o` for the publish folder). Expected: succeeds; the folder holds `Magpie.exe`. If a property the publish needs is missing (for example `WindowsAppSDKSelfContained`), add it to the host csproj and note it. Put the exact working command in the README.
- [ ] **Step 2: Search for leftovers.** `git grep -n -i "lewd" -- ':!docs/specs' ':!docs/temp'` (none), `git grep -n "download.js\|IJSRuntime\|InputFile" -- Noxy.NET.PoE2ItemFilter` (none), `git grep -n "https://" -- 'Noxy.NET.PoE2ItemFilter/*/wwwroot' 'Noxy.NET.PoE2ItemFilter/*.razor'` (none).
- [ ] **Step 3: Final suite and builds** (suite; host build; each plain library builds).
- [ ] **Step 4: Update the spec** (Status built for step 1; "Built" section with what exists, rulings, and what remains: step 2).
- [ ] **Step 5: Report what the user checks by hand** in the running app (start the published `Magpie.exe`): it opens with the same screens and an offline icon font; Export filter saves JSON where you choose, Compile and save writes a `.filter` the game loads; Import filter and Import group open the picker and apply; Cancel in any dialog changes nothing; edit something, close the window without exporting, start again and the restore offer appears (Restore brings the filter back, Discard removes the copy); after exporting the JSON no offer appears; the window reopens where you left it.
