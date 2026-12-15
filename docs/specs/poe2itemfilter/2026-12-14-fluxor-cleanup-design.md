# Item filter: a cleaner Fluxor setup

## Intent

The current Fluxor setup is a first best guess. The aim is to bring it close to a good implementation, without replacing Fluxor and without changing how the app looks.

## What is wrong now

- `Filter`, `FilterGroup`, `FilterBlock` and `FilterRule` can be changed in place, so their copy constructors copy everything beneath them. Every `with` gives unchanged parts new instances (a color edit copies every group).
- Selectors that build a new list or dictionary always count as changed (checked against Fluxor 6.11), so their components redraw on any filter change.
- Actions carry a whole new object (`SetBlockAction`), so components build the edit.
- A missing group, block or rule comes back as a new "default" one. `ExportGroup` compares against `FilterGroup.Default`, which can never match, since each has a new ID.
- File actions, `IsLoading` and editing share one feature. Only some file actions set the flag, and only saving reports a failure.
- One reducer file of about 370 lines holds every action and edit.

## Goals

- The state cannot be changed in place; an edit keeps every part it did not touch as the same instance.
- An edit that changes nothing returns the same state.
- A component redraws only when what it shows changed.
- Actions say what the user did; the reducers (and the domain's `With...` methods) make the change.
- Every failed file operation tells the user.

## Non-goals

- Replacing Fluxor, undo and redo, any change of layout or styling.
- The shell, settings and recovery features, beyond what the changes above require.

## Anti-goals

- A filter or export file that loaded before and now loads differently, or compiles to different text.
- Base types changing order on screen, in the saved file or in the compiled filter.

## Approaches

1. **One filter state, organised, with immutable models (chosen).** Fixes the cause of the copying. Touches the domain, storage tests and the compiler tests.
2. **Fluxor layer only.** Smaller and safer, but the copying and many of the redraws stay.
3. **Separate states for groups and colors.** Importing a group or block changes both, and saving has to put them together again. Not worth it at this size.

## Design

### Models

- `set` becomes `init`; the deep-copying constructors are removed.
- List properties are declared `IReadOnlyList<T>`, and `init` copies what it gets into an `ImmutableList<T>` (an `ImmutableList` is kept as it is). They cannot be declared `ImmutableList<T>`: with the `$id`/`$ref` references every saved file uses,
  System.Text.Json refuses to read into immutable types (checked), so no existing file would load. The file format does not change.
- `BaseTypeList` and `ClassList` are lists, **not** hash sets, which could reorder them. `init` keeps them free of duplicates.
- `CustomColorCollection` is declared `IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>`, and `init` copies it into a private read-only dictionary. **Not** a sorted one: the color types keep their order, which is the order of the color
  comments in the compiled filter.
- `ClassList` has no setter today, so it is never read back from a file. With `init` it is. Nothing in the app sets it.

### Features

```
Features/Editing/  FilterState, selectors, and one actions + reducers file each for imports, groups, blocks, rules, colors
Features/Files/    FilterFileState (busy), actions, reducers, effects
```

(Not `Features/Filter/`: that namespace would hide the `Filter` model.)

- Actions are top-level records, as in the shell and recovery features.
- Intent actions replace the `Set...` ones, for example `AddGroup`, `RenameBlock`, `SetBlockVisibility`, `SetBlockColor`, `ChangeRuleKeyword`, `MoveRule(ruleID, targetRuleID)`, `RenameColor`.
- Import effects end in an edit of the filter state (`ReplaceFilter`, `MergeGroup`, `MergeBlock`). A cancelled dialog changes nothing.

### Selectors

- Return the state's own instances. A missing item is `null`; a component given `null` renders nothing, and `GroupPage` shows what it shows now for a missing group. `SelectGroupExists` goes.
- A selection that has to build a list (IDs) is selected with a comparer that compares the items.

### File operations

- `FilterFileState` counts running operations; "Compile and save" is disabled while any run. Every file operation goes through it.
- A failure shows an error toast. So does importing a file that cannot be read. A cancelled dialog is silent.

## Testing

- **Before the models change:** tests that load a filter file and group and block exports covering every rule type, and record the compiled text and saved JSON. They must still pass afterwards.
- Reducer tests: untouched parts are the same instance; an edit that changes nothing returns the same state.
- Selector tests: an unrelated edit raises no change.
- Effect tests: each failure shows a toast.
- By hand, in the app: editing, drag to reorder, import, export, recovery. There are no component tests.

## Left to the builder

File and action names, and the order of the work.

## Built

Built as designed, on 2026-12-14. Where it differs, or says more:

- Import filter only takes a file that holds groups. A group or block export is JSON too, and used to replace the open filter with an empty one without a word.
- Editing a palette color changes the color list only: a rule keeps the color it holds, as before.
- Compatibility is held by `FilterFileCompatibilityTest`: files and compiled text recorded before the models changed.

**Open.** The hand checks in the running app were not done. Minor: `ChangeRuleValueAction` carries a whole rule and would overwrite a keyword change made in between; setting base types with duplicates equal to the stored list still makes a new block; Ctrl+S
runs while file operations are busy.
