# Parameter Defaults Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bring every optional `[Parameter]` in the repo to the agreed default pattern: reference types use `field` with `[AllowNull]`, enums, bools and ints are nullable with an `XCurrent` property.

**Architecture:** A source-scanning unit test (in the style of `StyleRuleTest`) states the convention and lists every violation, so the conversion tasks go from red to green folder by folder. The test is the inventory; no list in this plan has to be kept up to date.

**Tech Stack:** Blazor (Razor components, C# 14 `field` keyword), xunit v3 (`Noxy.NET.Test.UnitTest`).

**Spec:** none. The rule is in the memory note `feedback_parameter-defaults-field-vs-current.md` and was settled in the 2026-12-02 conversation (see Global Constraints). `LibraryContextMenu.razor` (`SelectedSet`, `SelectedKeyList`) and `Dialog.razor` (`HasCloseButton` / `HasCloseButtonCurrent`, `Size` / `SizeCurrent`) are the reference examples.

## Global Constraints

- A parameter without `required` / `EditorRequired` is optional. Everything below is about optional parameters only.
- **Reference type** with a fresh-empty default or a fallback (lists, sets, dictionaries, strings, fragments): `[Parameter, AllowNull] public List<Guid> X { get => field ??= []; set; }`. A set or dictionary needs `new HashSet<Guid>()` / `new Dictionary<K, V>()`, because `[]` cannot target `IReadOnlySet` or `IReadOnlyDictionary`. A fallback to something else is `get => field ?? Fallback`. Needs `@using System.Diagnostics.CodeAnalysis` in a `.razor` file.
- **Enum, bool, int and other value types:** the parameter is nullable (`bool? Disabled`) with no initializer, plus `private bool DisabledCurrent => Disabled ?? false;` holding the former default. The component's own code and markup read `XCurrent`, never `X`.
- **Two-way bound parameters** (a sibling `[Parameter] EventCallback<T> {Name}Changed` exists, such as `Open` / `OpenChanged`) stay as they are: non-nullable, no `Current`.
- **Null that means something** (`Guid? PlaylistID`, `Func<…>?`, `EventCallback`, `RenderFragment?` with no fallback) stays plain nullable, with no `Current`.
- Never `?? new …` inside a getter that is read repeatedly (it allocates on every read). Use `field ??=`.
- Callers keep compiling unchanged: passing a `bool` to a `bool?` parameter is fine.
- No commits: `git add` new files only. Do not change `StyleRuleTest` or any CSS.
- Run the unit tests as an executable: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`. Compile-check the App by building into a scratch folder (see memory `reference_running-tests-and-app-build.md`, including the SDK 10 `global.json` trick while `dotnet --version` is 11).

## Review Focus

- A converted `bool?` that a component reads directly (`X` instead of `XCurrent`) in `@if (X)`: it must not compile or must be caught by review; check every converted file for leftover reads of the raw parameter.
- A parameter whose former initializer was not the type's default (`= true`, `= 3`, `= 0.01`, `= RowSelectEnum.CheckboxOnly`): the value must move into `XCurrent`, not be lost.
- A parameter read through `@ref` or by a subclass (`BaseInput<T>` and the input controls inherit parameters): changing its type must not break the derived component.
- A parameter used in `data-*` attributes or `@bind-` expressions: `@bind-X` needs the non-nullable two-way form, so those must stay in the exception above.
- A collection parameter that a parent passes `null` explicitly: with `[AllowNull]` it must give an empty collection, not a null reference.

---

### Task 1: The convention test

**Files:**
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Fixtures/ParameterFileFixture.cs`
- Create: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/ParameterRuleTest.cs`

**Interfaces:**
- Produces: `ParameterFileFixture.SourcePathList()` (every `*.razor` and `*.cs` under `Noxy.NET.UI` and `Noxy.NET.MediaPlayer`, skipping `bin`, `obj`, `lib`, as `StyleFileFixture.ComponentStylePathList` does), `ParameterFileFixture.OptionalValueTypeList(string source)` and `ParameterFileFixture.OptionalCollectionList(string source)`, each returning `List<string>` of `"Name"` violations found in one file's text.

- [ ] **Step 1: Write the failing tests** in `ParameterRuleTest`, using the repository-root helper `StyleFileFixture.RepositoryRoot()` (make it `internal`/`public` if it is private):
  - `NoOptionalParameter_IsANonNullableValueType`: `Assert.Empty` over every source file of `ParameterFileFixture.OptionalValueTypeList`, each message prefixed with the file name.
  - `NoOptionalParameter_IsACollectionWithAnInitializer`: same with `OptionalCollectionList`.
  - `TheScanners_FindAViolationAndSkipTheExceptions`: feed each scanner small source strings and assert it finds `"Disabled"` in `[Parameter] public bool Disabled { get; set; }`, and finds nothing for `[Parameter] public bool? Disabled { get; set; }`, `[Parameter] public required bool Disabled { get; set; }`, `[Parameter, EditorRequired] public bool Disabled { get; set; }`, and a `bool Open` that has `[Parameter] public EventCallback<bool> OpenChanged { get; set; }` in the same source. For collections, it finds `X` in `[Parameter] public List<Guid> X { get; set; } = [];` and nothing in `[Parameter, AllowNull] public List<Guid> X { get => field ??= []; set; }`.
  - `TheSourceFilesExist_SoTheRulesAboveAreNotAskingNothing`: `Assert.NotEmpty(ParameterFileFixture.SourcePathList())`.
- [ ] **Step 2: Run** `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*ParameterRuleTest"`. Expected: the scanner test fails (scanners not written), then after Step 3 the two `NoOptional…` tests fail with the full list of violations (about 80 value-type parameters and about 10 collections at the time of writing).
- [ ] **Step 3: Implement the scanners** in `ParameterFileFixture` with a regex over the source text: a `[Parameter…]` attribute on its own line, the next line a `public` property whose type is `bool`, `int`, `long`, `double`, `float`, `decimal`, `TimeSpan`, `Guid`, or a name ending in `Enum` (value types) with no `?`, no `required`, and no `EditorRequired` in the attribute; for collections, a `List<`, `IReadOnlyList<`, `IReadOnlySet<`, `HashSet<`, `Dictionary<` or `IReadOnlyDictionary<` type with `= ` after the closing brace. Skip a property when the same source has a `{Name}Changed` `EventCallback` parameter. Every enum in the repo is named `...Enum` (the one exception, a private nested `StoreResult` in `AlbumArtService`, is now the top-level `AlbumArtStoreResultEnum`), so the name suffix is enough to recognise one; say so in a comment on the scanner.
- [ ] **Step 4: Run the scanner test** (`TheScanners_…`). Expected: PASS. The two `NoOptional…` tests stay red; that is the work list.
- [ ] **Step 5:** `git add` the two new files. Do not commit.

### Task 2: Reference-type parameters to `field`

**Files:**
- Modify: every file the `NoOptionalParameter_IsACollectionWithAnInitializer` test names (start with `ContextMenu`, `MediaFileTable`, `QueueList`, `SearchResultView` and the playlist and library components).

**Interfaces:**
- Consumes: the pattern in Global Constraints (see `LibraryContextMenu.razor` for the finished form).

- [ ] **Step 1: For each named parameter** replace `{ get; set; } = [];` (or `= new …()`) with the `field ??=` getter, add `AllowNull` to the attribute, add the `@using System.Diagnostics.CodeAnalysis` line if the file has none. Update the parameter's comment so it says what an unset value means.
- [ ] **Step 2: Check each file for reads that relied on the initializer**, such as code that tests the parameter against `null` or compares it by reference. Fix with the same meaning.
- [ ] **Step 3: Run** `-class "*ParameterRuleTest"`. Expected: `NoOptionalParameter_IsACollectionWithAnInitializer` PASS.
- [ ] **Step 4: Run the whole test suite and build the App** (Global Constraints). Expected: 0 failures except the still-red value-type test; build succeeds.

### Task 3: Value-type parameters in `Noxy.NET.UI.Shared`

**Files:**
- Modify: the files under `Noxy.NET.UI/Noxy.NET.UI.Shared` named by `NoOptionalParameter_IsANonNullableValueType` (about 90 files carry parameters; work folder by folder under `Components`, one build and test run per folder).

**Interfaces:**
- Produces: for each converted parameter `X`, a private `XCurrent` property of the former non-nullable type. Components that inherit a base class (`BaseInput<T>`, `BaseInputTextual<T>`) are converted together with the base, so a derived component never reads a changed type.

- [ ] **Step 1: Convert one folder** (start with `Elements`, then the others): make the parameter nullable, drop the initializer, add `XCurrent => X ?? <former default>`, and replace every read of `X` in that component's markup and code with `XCurrent`. `bool Disabled` with no initializer becomes `?? false`.
- [ ] **Step 2: Leave the exceptions** from Global Constraints alone (two-way parameters such as `Open`, `Value`).
- [ ] **Step 3: Run** `-class "*ParameterRuleTest"` and watch the violation list shrink. After the last folder the shared project's files must not appear in it.
- [ ] **Step 4: Build the App** and run the whole suite after each folder. Expected: build succeeds, 0 failures other than the still-red value-type test.

### Task 4: Value-type parameters in the App

**Files:**
- Modify: the files under `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.App/Components` and `Pages` named by the test (about 70 component files and 6 pages).

- [ ] **Step 1: Convert** as in Task 3, folder by folder: `Components/MediaFiles`, `Components/Lyrics`, `Components/ContextMenus`, `Components/Dialogs`, then the rest and `Pages`.
- [ ] **Step 2: Check the former initializers** that were not the type's default: `RowSelect = CheckboxOnly`, `Sort = Title`, `StepMilliseconds = 1000`, `FineStepMilliseconds = 100`, `TextScale = 1`, `Step = 0.01`, `MaxVisible = 3`, `DefaultDuration = 5s`, `AcceptStatus`, `Side`, `Align`, `ShowArrows = true`. Each must reappear as the `??` fallback of its `Current`.
- [ ] **Step 3: Run** the whole suite and build the App. Expected: `ParameterRuleTest` fully PASS, the whole suite PASS, build succeeded.

### Task 5: Close out

- [ ] **Step 1: Run the whole suite** and the App build one last time.
- [ ] **Step 2: Hand the list to the user for a manual pass**: the components with the most parameters (`MediaFileTable`, `QueueList`, `Dialog`, `ContextMenu`, `PageHeader`) in the running app, since there is no component-test library. Say plainly that only compilation and the scanner were checked.
- [ ] **Step 3:** `git add` new files only. Do not commit.
