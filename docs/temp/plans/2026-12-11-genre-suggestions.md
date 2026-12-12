# Genre Suggestions Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** With a contact configured and an administrator's switch turned on, both song pages can suggest genres from MusicBrainz, and the user adds the ones they pick to the pending edit.

**Architecture:** The API looks genres up (a source behind an interface, spaced and cached) and serves `GET Media/{id}/GenreSuggestionList`. `Presentation` filters the names and adds a picked one to `SongEdit`. Each app only draws a button and a dialog with a checkbox list.

**Tech Stack:** .NET 10, ASP.NET Core, Mediator, Blazor (Windows and Android), xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-12-11-genre-suggestions-design.md`.

Paths are under `Noxy.NET.MediaPlayer/`. `App/` is the Android app, `Win/` the Windows app.

## Global Constraints

- **Never commit** unless the user asks.
- Tests never call the real MusicBrainz.
- No user details in requests to MusicBrainz: only title, artist and album, plus the configured User-Agent.
- Pages only compose components; no logic in markup; one class per file; texts in the `.resx` files and their Designers. Load the `blazor-scoped-css` skill before any `*.razor.css`.
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"` (same for `IntegrationTest`).

## Review Focus

1. Switch off or no contact: the server refuses and nothing is sent to MusicBrainz (Task 3).
2. Two users asking at once still give at most one request per second (Task 2).
3. A title or artist containing quotes or other search syntax is escaped (Task 2).
4. Adding a suggestion that matches an existing genre in another casing must not create a duplicate (Task 4).
5. The song changes while a lookup is running: old suggestions are not shown for the new song, and the same goes for a dialog closed and reopened (Task 5).

---

### Task 1: The admin switch

**Files:**
- Create: `Application/Configurations/ConfigGenreSource.cs`, and the query, command, request and response for the switch, next to the registration mode ones in `Application/`.
- Modify: `API/Controllers/AdminController.cs`, `API/appsettings.json`, the `Presentation` API client, `Win/Components/Admin/AdminSettings.razor`, `App/Components/Admin/AdminSettings.razor`, both `.resx` and Designers.
- Read first: `HandlerRegistrationMode`, `HandlerRegistrationModeSet`, `EntityServerSetting`.

**Produces:** `GET Admin/GenreSuggestions` (any signed-in user) → `ResponseGenreSuggestionStatus { bool IsAvailable, bool IsEnabled }`; `PUT Admin/GenreSuggestions` (policy `Administrator`).

- [ ] Integration tests: no contact gives `IsAvailable` false; the switch defaults to off; an administrator can turn it on; anyone else gets 403. Run: FAIL.
- [ ] `ConfigGenreSource`: `Contact` (empty by default), `MinimumScore` 90, `MaxCount` 8, `CacheHours` 24, `RequestSpacingMilliseconds` 1000. Available means the contact is not empty.
- [ ] Store the switch as a server setting, like the registration mode.
- [ ] Add the switch to both admin panels, shown to administrators only and only when available. Label: "Genre suggestions". Help: "Songs' titles, artists and albums are sent to MusicBrainz when someone asks for suggestions."
- [ ] Run these tests and `*ResourceText*`: PASS.

### Task 2: The MusicBrainz source

**Files:**
- Create: `Application/Interfaces/Services/IGenreSourceService.cs`, `Application/Services/MusicBrainzGenreSourceService.cs`
- Modify: `Application/ServiceCollectionExtensions.cs`
- Test: `Noxy.NET.Test.UnitTest/MediaPlayer/Genres/MusicBrainzGenreSourceServiceTest.cs`

**Produces:** `Task<List<string>?> IGenreSourceService.Find(string title, string artist, string? album, CancellationToken cancellationToken)`. An empty list means no match; `null` means the source is unavailable.

- [ ] Tests with a fake `HttpMessageHandler` and `FakeTimeProvider`: score below 90 gives empty; recording genres win; falls back to the release group (preferring the album's title), then the artist; sorted by votes, zero-vote ones dropped, at most 8; second identical call sends no request; two calls are spaced by a second; quotes in a title are escaped; no contact, HTTP 503 or a network error gives `null` and is not cached. Run: FAIL.
- [ ] Implement as a singleton: search `ws/2/recording?query=…&fmt=json`, then look up `inc=genres` on the recording, release group and artist in turn, stopping at the first with genres. All requests go through one gate that spaces them. User-Agent: `Noxy.NET.MediaPlayer/1.0 (<Contact>)`.
- [ ] Run: PASS.

### Task 3: The endpoint

**Files:**
- Create: `Application/Queries/Media/QueryGenreSuggestionList.cs`, `Application/Handlers/Media/HandlerGenreSuggestionList.cs`
- Modify: `API/Controllers/MediaController.cs`
- Test: `Noxy.NET.Test.IntegrationTest/MediaPlayer/Api/GenreSuggestionTest.cs`

**Produces:** `GET Media/{id}/GenreSuggestionList` → 200 with `List<string>`; 404 for a file that is not the user's; 403 with the switch off or no contact; 503 when the source gives `null`.

- [ ] Integration tests for those four, plus a song with no artist giving an empty list without calling the source. Register a fake `IGenreSourceService` in the test factory. Run: FAIL.
- [ ] Implement the query, handler and action. The handler reads the saved title, first artist and album, and checks that the feature is available and enabled before anything else.
- [ ] Run: PASS.

### Task 4: Shared app logic

**Files:**
- Create: `Presentation/Interfaces/Services/IGenreSuggestionService.cs`, `Presentation/Services/GenreSuggestionService.cs`
- Modify: `Presentation/Interfaces/Services/IApiClient.cs`, `Presentation/Services/ApiClient.cs`, `Presentation/ServiceCollectionExtensions.cs`

**Consumes:** `IMetadataActionService.Create(MetadataKindEnum.Genre, name, null)`, `MetadataSetModel.StateOf` / `Toggle`, `SongEdit.Model` / `SetModel`.

**Produces:** `Task<List<string>> GetList(SongEdit edit)` (without genres the edit already has) and `Task Add(SongEdit edit, string name)`.

- [ ] Tests: genres already chosen are left out, ignoring case; `Add` with an existing genre ticks it and creates nothing; with a new name creates it once, then ticks it; `Add` twice leaves it ticked. Run: FAIL.
- [ ] Implement. `Add` works on a clone of the genre model and hands it back with `SetModel`; nothing is saved.
- [ ] Run: PASS.

### Task 5: Both song pages

**Files:**
- Create: `Win/Components/Dialogs/GenreSuggestionDialog.razor` (+ css), `App/Components/Songs/GenreSuggestionSheet.razor` (+ css)
- Modify: `Win/Components/Songs/SongHeader.razor`, `SongRelationRow.razor`, `App/Components/Songs/SongEditor.razor`, `SongRelationRow.razor`, both `.resx` and Designers
- Read first: `Win/Components/Dialogs/MetadataSetDialog.razor`, `App/Components/Songs/MetadataPickerSheet.razor`, and both `MetadataCheckList.razor`.

**Consumes:** `IGenreSuggestionService`, `GET Admin/GenreSuggestions` through the API client.

- [ ] A "Suggest genres" icon button next to the genre row's edit button, shown only when the feature is available and enabled, disabled when offline.
- [ ] It opens the dialog (Windows) or a history-state bottom sheet (phone). Parameters: `Edit` (`SongEdit`, required), `OnChanged` (`EventCallback`).
- [ ] Opening loads the list with a loading state, then shows checkboxes, none ticked. "Add" is disabled until something is ticked; it calls `Add` for each ticked name, calls `OnChanged` and closes. Closing any other way changes nothing.
- [ ] Texts: "No suggestions found", "Genre suggestions are not available right now".
- [ ] Each opening starts fresh, and a late answer from an earlier one is ignored.
- [ ] On the phone, `OnChanged` also calls `PublishSession`.
- [ ] Build both apps and try it on each, with a real contact configured.

### Task 6: Wrap up

- [ ] Run all unit and integration tests.
- [ ] Add a "Built" section to the spec.
