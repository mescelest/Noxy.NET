# Phone Fixes and Polish Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix the phone app problems listed in the spec.

**Architecture:** Fixes in place with existing controls (`BottomSheet`, `MenuConfirmButton`, `ButtonConfirm`, history-state menus as in `SongMenuNavigation`, shared `TabSet`). Logic that can be tested goes in `Presentation` or the server; Razor and CSS are compile-checked and then checked on the phone.

**Tech Stack:** .NET 10 MAUI Blazor (Android), ASP.NET Core SignalR, Fluxor, xunit v3.

**Spec:** `docs/specs/mediaplayer/2026-12-08-phone-fixes-design.md`

All paths are under `Noxy.NET.MediaPlayer/` unless they start with `docs/` or `Noxy.NET.`. `App/` means `Noxy.NET.MediaPlayer.AndroidApp/`.

## Global Constraints

- **Never commit.** `git add` new files only.
- Load the `blazor-scoped-css` skill before any `*.razor.css`. Kebab-case classes; `::deep` chains start at your own element with `>` all the way; no outer margin on a component's root; ask before adding a CSS variable.
- Pages only compose components. No ternaries or `&&` in markup. Switches list every enum case. Required parameters use `[EditorRequired]`.
- `data-*` takes a bool and CSS selects `[attr]`; never select `aria-*`.
- UI text goes in `App/Resources/AndroidTexts.resx` (and its Designer) and says "song". No `Async` suffix without a sync twin.
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"`.
- App build: `dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp -p:OutDir=<scratchpad>/appout/` (check `dotnet --version`; SDK 10).

## Review Focus

1. Rename while offline: the name is kept and no error is shown; it is sent at the next connection (Task 2).
2. A long press that opens a menu must not also play, navigate or copy on release (Tasks 6, 7, 8).
3. Notification position after a seek or a pause is the new one, without being pushed on every tick (Task 3).
4. Pulling headphones during a short audio-focus loss (a call) must not resume on the speaker afterwards (Task 4).
5. An empty playlist shows "0 songs" and 0:00 on Home (Task 1).

---

### Task 1: Playlist duration and Home squares

**Files:** `Noxy.NET.MediaPlayer.Domain/Responses/Playlist/ResponsePlaylist.cs`, `Domain/Extensions/EntityPlaylistExtension.cs`, `Application/Models/Playlist/PlaylistSummary.cs`, `Application/Handlers/Playlist/*`, `Persistence/Repositories/PlaylistRepository.cs`, `Presentation/Services/PlaylistService.cs`; create `App/Components/Home/PlaylistTile.razor(.css)`; modify `HomeContent.razor(.css)`; delete `PlaylistPlayRow.razor(.css)`; tests in `Noxy.NET.Test/.../MediaPlayer/Playlists/`.

**Interfaces:** `ResponsePlaylist.Duration` (`required TimeSpan`), `PlaylistSummary(EntityPlaylist Playlist, int EntryCount, TimeSpan Duration)`, `ToResponse(int entryCount, TimeSpan duration)`.

- [ ] Failing tests: a detail response of entries lasting 1:00 and 2:30 has `Duration == TimeSpan.FromSeconds(210)`; an empty one `TimeSpan.Zero`; removing the 1:00 entry through the client `PlaylistService` leaves `150 s` before the server answers.
- [ ] Add the property; the compiler finds every construction site (`required`). The repository selects the entry durations and sums in memory (SQL cannot sum a time). If the client or server stores playlists in columns, add the column (no backfill; pre-production).
- [ ] `PlaylistTile` (`Playlist`, `OnPlay`, both required): a square `PlaylistArt` filling a two-column grid, a line across the art "12 songs · 48:10", name underneath in `--font-message`, ellipsized. Tap on the tile opens the playlist; a play button in a corner of the art keeps one-tap play.
- [ ] Run tests (`*Playlist*`): PASS. `git add` new files.

### Task 2: Device name reaches other devices

**Files:** `Application/Interfaces/Services/IDeviceRegistryService.cs`, `ILiveSessionService.cs`, their services, `API/Hubs/MediaHub.cs`, the `MediaHubMethodEnum`, `Presentation/Interfaces/Services/IRemotePlaybackService.cs`, `Services/RemotePlaybackService.cs`, `App/Components/Settings/DeviceNameField.razor`, the Windows device name field (it calls the same `SetName`), test fakes.

**Interfaces:** `MediaHubMethodEnum.RenameDevice`; `void IDeviceRegistryService.Rename(Guid userID, Guid deviceID, string name)`; `Task ILiveSessionService.AnnounceSessionList(Guid userID)` (publishes `NotificationSessionListChanged`); `Task IRemotePlaybackService.Rename()` (sends the stored name; does nothing while the hub is down; does not raise `Registered`).

- [ ] Failing tests: `DeviceRegistryServiceTest.Rename_ChangesTheNameOfARegisteredDevice`; `RemotePlaybackServiceTest.Rename_SendsTheStoredName` and `Rename_WhenTheHubIsNotUp_SendsNothing`.
- [ ] Implement. The hub method requires a registered device and applies the same name rules as `RequestRegisterDevice`. Do not reuse `RegisterDevice`: it resends the session to the caller.
- [ ] The name fields call `ServiceRemote.Rename()` after `SetName`.
- [ ] Tests PASS.

### Task 3: Position and duration in the notification

**Files:** `Presentation/Models/MediaKeyState.cs`, `App/Services/MediaSessionBridge.cs`, `App/Platforms/Android/Services/MediaKeyService.cs`; test `Presentation/MediaKeyStateTest.cs`.

**Interfaces:** `MediaKeyState(bool IsPlaying, string Title, string Artist, TimeSpan Position = default, TimeSpan Duration = default)`; `bool IsOutdatedBy(MediaKeyState next, TimeSpan elapsed)`.

- [ ] Failing tests: playing, `next.Position == Position + elapsed` → false; off by 5 s → true; paused with the same position after 60 s → false; changed `IsPlaying`, `Title` or `Duration` → true. Tolerance 2 s.
- [ ] Implement; the bridge keeps the last pushed state and its `TimeProvider` timestamp and pushes only when outdated. Position and duration come from `PlaybackDisplay`. Windows ignores the two new values.
- [ ] Android: `SetState(code, position ms, playing ? 1f : 0f)` and `MediaMetadata.MetadataKeyDuration`. Drag to seek: add `PlaybackState.ActionSeekTo` and `SessionCallback.OnSeekTo(long ms)`; `IMediaKeyService` gets `event Action<TimeSpan>? SeekRequested` (Windows declares it and never raises it), and `HotkeyService` passes it to `IPlaybackControlService.Seek` (test: `HotkeyServiceTest.SeekRequested_Seeks`).
- [ ] Tests PASS.

### Task 4: Pause when the output is unplugged

**Files:** `App/Platforms/Android/Services/AudioPlayer.cs`.

- [ ] Register a `BroadcastReceiver` for `AudioManager.ActionAudioBecomingNoisy` in the constructor (not exported); on receive set `_resumeOnFocus = false` under `_lock`, then `PauseSlots()`.
- [ ] Build.

### Task 5: Small fixes (search key, loaders, server tab, invite line, lyrics, remove selected)

**Files:** `App/Components/Search/SearchField.razor` (+ `.razor.js`), `Invites/InvitePanel.razor(.css)`, `InviteForm.razor(+css)`, `Admin/*.razor(.css)`, `Library/MetadataSongs.razor.css`, `Player/SongLyrics.razor.css`, `Layouts/RemoveSelectedButton.razor`.

- [ ] Search: Enter (the keyboard's search key) blurs the field, through the collocated module.
- [ ] Loaders: for each `<Loader` in `App/` and in shared components it hosts, the containers up to `main` take the free height while loading, so the loader is centered. While loading, render the loader alone.
- [ ] Server tab (`AdminSettings`): nothing but the loader until the rights and both role calls are done.
- [ ] Invite form: email and "expires after" share a line (email takes the rest); the button stays below.
- [ ] Lyrics: `.line` `line-height: 1.4`; `.lines` `row-gap: calc(var(--size-gap-md) * var(--lyrics-scale, 1))`, with `--lyrics-scale` set where both read it.
- [ ] Remove selected: a `ButtonConfirm` (`IsIcon`, confirm face icon `check`); still disabled with nothing selected (add `disabled` pass-through if `ButtonConfirm` drops it).
- [ ] Build.

### Task 6: Long press on the player's album art

**Files:** `App/Components/Player/FullPlayer.razor`.

- [ ] On `.cover`: `@oncontextmenu="OpenMenu"` with `preventDefault`, as `SongRow` does. Build.

### Task 7: Invitation, role and user rows with menus

**Files:** create `App/Components/Menus/AdminRow.razor(.css)` and `App/Services/RowMenuNavigation.cs`; modify `Invites/InviteRow`, `InvitePanel`, `Admin/AdminRoleCard`, `AdminRoles`, `AdminUserCard`, `AdminUsers`.

**Interfaces:** `AdminRow` parameters: `Icon` (required), `Title` (required), `Detail` (required), `HasMenu` (bool?), `ChildContent` (under the text; the role select), `MenuContent` (RenderFragment). It owns its `BottomSheet`, with a history state naming the row (`navigation.OpenRowMenu(Guid id)`, `IsRowMenuOpen(Guid id)`), and takes `ID` (required).

- [ ] `AdminRow`: icon, title over detail, `more_vert` when `HasMenu`, long press opens the same sheet, a divider under each row. Choosing an item closes the sheet (history back) before acting, as `PlaylistMenu.Delete` does.
- [ ] Invites (icon `mail`): Copy code when `Code` is not null, Revoke as `MenuConfirmButton`; no menu unless waiting.
- [ ] Roles (`badge`): Edit when `CanEdit`, Delete as `MenuConfirmButton` when `CanDelete`; no menu when neither.
- [ ] Users (`person`): the removal actions, all as `MenuConfirmButton` (Restore cancels the deletion, so it confirms too); no menu when blocked.
- [ ] User role place: the select when it can be changed; otherwise text "You" for the caller (`AdminUserListModel.IsCaller`), else `AdminUserListModel.RoleTextOf` (which says Administrator). The detail line no longer repeats the role.
- [ ] With the spec's role report in mind, change an ordinary user's role on the phone; if the select fails, debug it (superpowers:systematic-debugging). Build.

### Task 8: Administration tabs, title and new-role button

**Files:** `App/Components/Admin/AdminPanel.razor(.css)`, `AdminRoles.razor`, create `Admin/NewRoleButton.razor`, `Layouts/AppHeader.razor`, `Services/PageLocation.cs`; test `AdminSectionTest.cs` if logic moves to `AdminSection`.

- [ ] Tabs: full width, equal parts, underline on the current one. Keep the links and addresses (shared `TabSet` does not navigate, so it is not used).
- [ ] Title "Administration - Users" / "- Roles" / "- Server"; on `/admin` the first section of the rights (`AdminSection.FirstFor`); plain "Administration" until rights load. `AppHeader` reads `FeatureRightsState`.
- [ ] `NewRoleButton`: ghost `add` icon in the header on the Roles tab, owning the dialog with `AdminRoleForm`, as `NewPlaylistButton` does. `AdminRoles` reloads after a save (a Fluxor action or a small scoped notifier, matching `SelectedRows`). Remove the old button; keep the dialog for Edit.
- [ ] Build.

### Task 9: Setting help in the bottom sheet

**Files:** `App/Components/Settings/SettingHelp.razor(.css)`.

- [ ] Replace the `Popover` with a `BottomSheet` headed by the setting's label (add required `Label`, passed by `SettingRow`) with the help text under it, padded like the song menu; history state through `RowMenuNavigation`'s pattern keyed by `SettingKey`, so Android back closes it. Build.

### Task 10: Finish

- [ ] Run all tests and the App build; both pass.
- [ ] Add a "Built" section to the spec, with what to check on the phone: sign out asks twice, headphones, notification time, rename seen on Windows, keyboard search key, long presses, loaders.
