# Phone Home Page Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The phone app opens on a Home page with a Continue card and the recently played playlists.

**Architecture:** Phone components on the shared `IHomeService`; `ContinueInfo` gains the album and length. The song list moves from `/` to `/songs`.

**Tech Stack:** .NET 10, MAUI Blazor Hybrid (Android), Fluxor, xUnit.

**Spec:** `docs/specs/mediaplayer/2026-12-07-phone-home-design.md`

## Global Constraints

- Never commit; `git add` new files. Paths below are relative to `Noxy.NET.MediaPlayer/` unless they start with `Noxy.NET.Test/`; `App/` means `Noxy.NET.MediaPlayer.AndroidApp/`.
- Pages only compose components (no CSS or code in pages). Use skill `blazor-scoped-css` before writing any `*.razor.css`.
- CSS: `var(--…)` only, lowercase kebab-case classes (root type-name class excepted), no outer margin on a component's root, nothing depending on hover. **Ask before adding a CSS variable** (this plan needs none).
- No ternaries or `&&` in markup; `[Parameter, EditorRequired]`, never `required`; no `Async` suffix without a sync twin.
- UI text says "song" and lives in `App/Resources/AndroidTexts.resx` (plus its `Designer.cs`).
- Build (from a scratch folder holding `global.json` `{"sdk":{"version":"10.0.404","rollForward":"disable"}}`): `dotnet build "<repo>/Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/Noxy.NET.MediaPlayer.AndroidApp.csproj"`.
- Tests (repo root): `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`. The test project does not render the Android components.

## Review Focus

- A song with no length shows the position alone, no dangling "/". (Task 1 test)
- Long title, artist or playlist name is cut with "…" and never pushes the time or play button off screen. (Task 3 device check)
- While this phone controls another device: no Continue block, and the mini player shows. (Task 3 device check)
- A playlist created from the empty state appears on Home without leaving the page. (Task 3 device check)
- Pausing while on Home brings the Continue block and hides the mini player; playing does the reverse. (Task 3 device check)

---

### Task 1: Continue carries the album and length

**Files:**
- Modify: `Noxy.NET.MediaPlayer.Presentation/Models/ContinueInfo.cs`, `Noxy.NET.MediaPlayer.Presentation/Services/HomeService.cs`
- Test: `Noxy.NET.Test/Noxy.NET.Test.UnitTest/MediaPlayer/Presentation/HomeServiceTest.cs`

**Interfaces:**
- Produces: `record ContinueInfo(string? Title, string? Artist, double PositionSeconds, Guid? AlbumID, TimeSpan? Duration)` with `string TimeText { get; }`. The Windows `ContinueCard` only reads the first three and does not change.

- [ ] **Step 1: Write the failing tests.** `AddMedia` gets `Duration = TimeSpan.FromSeconds(228), AlbumID = Guid.CreateVersion7()`. Existing expectations that use `AddMedia` become `new("Song", "Band", 15, media.AlbumID, media.Duration)` (same shape for the others; the inline media of the first Continue test has `null, null`). Add:

```csharp
[Theory]
[InlineData(134, 228, "2:14 / 3:48")]
[InlineData(134, null, "2:14")]
public void ContinueInfo_TimeText_ShowsPositionAndLengthWhenKnown(int position, int? length, string expected)
{
    TimeSpan? duration = length is { } seconds ? TimeSpan.FromSeconds(seconds) : null;

    Assert.Equal(expected, new ContinueInfo("Song", "Band", position, null, duration).TimeText);
}
```

- [ ] **Step 2: Run the tests.** Expected: build failure, `ContinueInfo` has no such arguments.
- [ ] **Step 3: Implement.** `HomeService.GetContinue` fills `AlbumID` and `Duration` from the media file it already reads. `TimeText` uses the existing `ToDurationText()` extension.
- [ ] **Step 4: Run the tests.** Expected: all pass.

### Task 2: The song list moves to `/songs`

**Files:**
- Create: `App/Pages/Songs.razor` (`@page "/songs"`, the markup of today's `Home.razor`)
- Modify: `App/Components/Library/LibraryTabs.razor` (Songs link: `href="songs"`, no `Match`), `App/Components/Layouts/BottomNavigation.razor`, `AndroidTexts`

**Interfaces:**
- Produces: bottom navigation Home (`href=""`, `Match="NavLinkMatch.All"`, icon `home`, text `NavHome` = "Home"), Library (`href="songs"`), Queue, Settings. Route `/` is free for Task 3.

- [ ] **Step 1:** Make the changes; `Pages/Home.razor` becomes just `<h1>@AndroidTexts.HomeTitle</h1>` (`HomeTitle` = "Home") inside the usual `<div class="@CssClass">`.
- [ ] **Step 2:** Build. Expected: 0 errors. `git add` the new page.

### Task 3: Home content

**Files:**
- Create in `App/Components/Home/`: `HomeContent.razor(.css)`, `ContinueCard.razor(.css)`, `PlaylistPlayRow.razor(.css)`, `AlbumArt.razor(.css)`, `PlaylistArt.razor(.css)`
- Modify: `App/Pages/Home.razor` (heading plus `<HomeContent/>`), `App/Components/Player/MiniPlayer.razor`, `App/_Imports.razor`, `AndroidTexts`

**Interfaces:**
- Consumes: `ContinueInfo` (Task 1), `IHomeService.Get()` returning `HomeModel(RecentList, Continue, HasPlaylists)`.

- [ ] **Step 1: `AlbumArt` and `PlaylistArt`.** Copy from `Noxy.NET.MediaPlayer.WindowsApp/Components/MediaFiles/AlbumArt.razor(.css)` and `Components/Playlists/PlaylistArt.razor(.css)`, same names, parameters and behaviour; the no-art icon of `AlbumArt` is `music_note`. (The apps share no Razor library, and creating one is outside this work.)
- [ ] **Step 2: `ContinueCard`** (`Info`, `OnContinue`). One `<button>` as the whole card, bordered like the Windows `ContinueCard`. `AlbumArt` with `Size="var(--size-art-lg)"`; over its middle a `play_arrow` in a round backdrop of `color-mix(in srgb, var(--color-dark) 40%, transparent)`, icon `var(--color-light)`, always visible. Right: title (ellipsis), then a line with artist (ellipsis, takes the remaining width) and `Info.TimeText` (never shrinks).
- [ ] **Step 3: `PlaylistPlayRow`** (`Playlist`, `OnPlay`). `<li>`: a link to `playlist/{ID}` holding `PlaylistArt Hue="Playlist.ArtHueCurrent" Size="var(--size-art-md)"`, the name (ellipsis) and the count ("1 song" / "{0} songs", reuse an existing `AndroidTexts` entry if one says this); beside it, not inside it, a ghost icon button `play_arrow` labelled "Play {name}". Fixed row height.
- [ ] **Step 4: `HomeContent`.** Takes loading, reloading and error toasts from `Noxy.NET.MediaPlayer.WindowsApp/Pages/Home.razor`, and also reloads on `IRemotePlaybackService.Changed`; unsubscribes on dispose. Renders nothing before the model is there. Then:
  - `Continue` not null: `<h2 class="section-title">` "Continue where you left off" and the card; click calls `IPlaybackControlService.Continue()`.
  - `HasPlaylists`: heading "Recently played" and the rows; play calls `IPlaylistService.Play(id)`.
  - Otherwise: `EmptyState` titled `AndroidTexts.PlaylistsEmpty` and `<NewPlaylistButton/>`.
  - Section headings are small: `font: var(--font-label)`, `color: var(--color-muted)`.
- [ ] **Step 5: `MiniPlayer`.** Inject `NavigationManager` is already there; `IsVisible` also requires that not both: the current relative path is empty (Home) and `ServicePlaybackControl.CanContinue`. Subscribe to `LocationChanged` to re-render, unsubscribe on dispose.
- [ ] **Step 6:** Build and run the tests. Expected: 0 errors, all pass. `git add` the new files.
- [ ] **Step 7: Check on the phone** (`adb devices`, then build with `-t:Install`): the app opens on Home; the five Review Focus lines that name this task; card tap resumes; row tap opens without playing; row button plays; airplane mode still shows Home. Check `topResumedActivity` before any `adb input`.

### Task 4: Close out

- [ ] After the user has tried it: add a "Built" section to the spec (including the two copied art components), then delete this plan.
