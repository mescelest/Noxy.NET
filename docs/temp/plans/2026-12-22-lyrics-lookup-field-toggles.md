# Lyrics Lookup Field Toggles Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In "Find lyrics online" (Windows), Title, Artist and Album can each be left out of the search without erasing their text.

**Architecture:** A value object says which fields are on and turns the typed terms into the searched terms. A small service keeps it in the device preferences. The dialog shows each field as a checkbox and a text
box. The server does not change.

**Tech Stack:** .NET 11, MAUI Blazor, xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-12-22-lyrics-lookup-field-toggles-design.md`

## Global Constraints

- Default: only Title is ticked.
- The ticks are a setting on the device (`IDevicePreferenceStorage`), not an account setting.
- Unticking affects the search only; `OnChosen` still gets all three texts.
- Never commit; `git add` new files.
- Read the `blazor-scoped-css` skill before writing any `.razor.css`. Components set no outer margin; no inline logic in markup; `[EditorRequired]`, not `required`; lowercase CSS classes.
- UI text says "song", never "media file". No new CSS variables without asking.
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"` (`dotnet test` does not work).

## Review Focus

- Stored value missing, garbled or the wrong length: the default, not a crash (Task 1).
- Preference store throws on read or write: the dialog still opens and searches (Task 1).
- "Reset preferences" must forget the ticks (Task 1).
- Dialog closed, or opened again, while the ticks are still being read: no search from the old opening (Task 2, by reading the code; no component tests exist).
- A field ticked or unticked while a search is running: the running search finishes unchanged, the next one uses the new ticks (Task 2, by hand).

---

### Task 1: Which fields are searched, and remembering it

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Models/LyricsLookupFields.cs`
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.Presentation/Services/LyricsLookupFieldStorage.cs`
- Modify: `.../Presentation/PresentationConstants.cs`, `.../Presentation/ServiceCollectionExtensions.cs` (next to `ServerAddressCheck`), `.../Presentation/Services/DeviceResetService.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/LyricsLookupFieldsTest.cs`, `LyricsLookupFieldStorageTest.cs`, `DeviceResetServiceTest.cs`

**Interfaces (Produces):**
- `record LyricsLookupFields(bool IsTitle, bool IsArtist, bool IsAlbum)`
  - `static LyricsLookupFields Default` = `(true, false, false)`
  - `bool IsAlbumAvailable` = `IsTitle`
  - `LyricsLookupTerms Apply(LyricsLookupTerms terms)`: a term that is off is null; Album is also null when Title is off. `IsAlbum` itself is kept.
  - `string ToText()` and `static LyricsLookupFields Parse(string? text)`: three characters of `0`/`1`, in the order Title, Artist, Album; anything else gives `Default`.
- `class LyricsLookupFieldStorage(IDevicePreferenceStorage, ILogger<LyricsLookupFieldStorage>)`, registered as a singleton
  - `Task<LyricsLookupFields> Load()`, `Task Save(LyricsLookupFields fields)`; neither throws (log the exception type, as `FeatureShellEffects` does).
- `PresentationConstants.LyricsLookupFieldsKey = "lyricsLookupFields"`

- [ ] **Step 1: Write the failing tests**

```csharp
// LyricsLookupFieldsTest
[Theory]
[InlineData(true, false, false, "T", null, null)]
[InlineData(true, true, true, "T", "A", "B")]
[InlineData(false, true, true, null, "A", null)]
[InlineData(false, false, false, null, null, null)]
public void Apply_KeepsOnlyTheTermsThatAreOn(bool isTitle, bool isArtist, bool isAlbum, string? title, string? artist, string? album)
{
    Assert.Equal(new LyricsLookupTerms(title, artist, album), new LyricsLookupFields(isTitle, isArtist, isAlbum).Apply(new("T", "A", "B")));
}

[Fact]
public void Apply_LeavesNothingToSearchFor_WhenTheOnlyTickedFieldIsBlank()
{
    Assert.True(LyricsLookupFields.Default.Apply(new(" ", "Artist", "Album")).IsEmpty);
}

[Theory]
[InlineData(null)]
[InlineData("")]
[InlineData("11")]
[InlineData("1111")]
[InlineData("yes")]
public void Parse_GivesTheDefault_ForAnythingUnreadable(string? text) => Assert.Equal(new LyricsLookupFields(true, false, false), LyricsLookupFields.Parse(text));

[Fact]
public void Parse_ReadsWhatToTextWrote() => Assert.Equal(new LyricsLookupFields(false, true, true), LyricsLookupFields.Parse(new LyricsLookupFields(false, true, true).ToText()));

// LyricsLookupFieldStorageTest (FakeDevicePreferenceStorage, NullLogger)
[Fact] Load_GivesTheDefault_WhenNothingIsStored          // Default
[Fact] Load_GivesWhatWasSaved                             // Save((false,true,false)) then Load
[Fact] LoadAndSave_DoNotThrow_WhenTheStoreCannotBeReached // Failure = new IOException(); Load is Default

// DeviceResetServiceTest
[Fact] ResetPreferences_RemovesTheLyricsLookupFields      // Set the key to "111"; after reset Get is null
```

- [ ] **Step 2: Run them; expect a build error because the types do not exist**

Run: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*LyricsLookupField*"`

- [ ] **Step 3: Implement the two types, the constant, the registration, and the removal in `ResetPreferences`**

- [ ] **Step 4: Run `-class "*LyricsLookupField*"` and `-class "*DeviceResetServiceTest"`; expect all to pass**

- [ ] **Step 5: `git add` the new files**

### Task 2: The dialog

**Files:**
- Create: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp/Components/Dialogs/LyricsLookupField.razor` and `.razor.css`
- Modify: `.../Components/Dialogs/LyricsLookupDialog.razor` and `.razor.css`
- Modify: `.../WindowsApp/Resources/AppTexts.resx` and `AppTexts.Designer.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces: `LyricsLookupField`, one checkbox and one text box, with parameters `string Label` (placeholder and aria-label), `string ToggleLabel` (the checkbox's aria-label), `string? Value`, `EventCallback<string?> ValueChanged`,
  `bool? IsOn`, `EventCallback<bool> IsOnChanged`, `bool? IsAvailable` (null means true). The required ones are `[EditorRequired]`.

- [ ] **Step 1: Add the texts** `LyricsLookupSearchByTitle` = "Search by title", `LyricsLookupSearchByArtist` = "Search by artist", `LyricsLookupSearchByAlbum` = "Search by album", each with a comment.

- [ ] **Step 2: Write `LyricsLookupField`**
  - `InputControlCheckbox Option="true"` then `InputControlText OnInputDelay="0"`.
  - The text box is disabled when not on or not available. The checkbox is disabled when not available, and keeps its tick.
  - The root carries `CssClass`. The text box takes the width the checkbox leaves. Check that a disabled text box looks greyed; if it does not, style it on `[disabled]` with existing variables.

- [ ] **Step 3: Use it three times in `LyricsLookupDialog`**
  - Field `_fields` (`LyricsLookupFields`, starts at `Default`). A tick changes it and calls `Save`.
  - Album gets `IsAvailable="_fields.IsAlbumAvailable"` through a named property.
  - `IsSearchDisabled` and the choice between hint and search on opening use `_fields.Apply(CurrentTerms).IsEmpty`.
  - `Search` sends `_fields.Apply(CurrentTerms)`. `OnChosen` keeps getting `CurrentTerms`.
  - On opening: take `int number = ++_loadNumber`, clear the old results, await `Load()`, and return if `number != _loadNumber`. Then show the hint or search.
  - In the dialog's CSS, the two `.TemplateInputControlTextual` rules under `.terms` become one rule giving each `.LyricsLookupField` `flex: 1 1 0; min-width: 0`.

- [ ] **Step 4: Compile**

Run: `dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.WindowsApp -p:OutDir=<scratchpad>/appout/`
Expected: 0 errors.

- [ ] **Step 5: Run the whole unit test project; expect all to pass**

Run: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`

- [ ] **Step 6: `git add` the new files; add a "Built" section to the spec; delete this plan**

- [ ] **Step 7: Give the user the hand checks** (the GUI cannot be driven from here)
  - Open from a song: searches by title alone; Artist and Album are greyed with their text.
  - Tick Artist, close, reopen: still ticked.
  - Untick Title: Album and its checkbox grey out; Search needs a ticked Artist.
  - Change a tick while a search runs: it finishes; the next search uses the new ticks.
  - Use a match with Artist unticked: the saved lyrics still carry the typed artist.
