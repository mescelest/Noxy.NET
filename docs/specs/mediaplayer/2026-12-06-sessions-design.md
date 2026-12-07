# Sessions: several live sessions per account, and the device role label

Approach: the live session of the remote-playback design (`2026-11-16-remote-playback-design.md`) stops being "the one session of the account" and becomes one of several, each with an ID. A device is in at most one session. A synced account setting decides how
a device ends up in one; the player bar shows the device's role in it.

This supersedes the parts of the remote-playback design that say "one live session per account" and "at most one active device per account". Everything else there (queue edits, deltas, transfer, volume, teardown, local copy) stays and now applies per session.

## Intent

Today every signed-in device of an account is pulled into the same live session: one plays, the rest control it. The user wants devices that can do their own thing. The example: a partner is over and the music keeps playing at home on the PC, while the user
goes for a run and plays their own music on the phone. Neither controls the other. A device must also be able to leave a session and join one, by hand, at any time.

The second part is the player bar label. It shows "This device" or "Playing on {name}", which changes the bar's size with the device name. It should show the **role** of the device instead (**Player**, **Remote**, **Solo**), and clicking it shows the details
(session, device names). The text also tells the user that something joined or left their session, because it changes by itself.

## Goals

- Several live sessions per account at once. Each has an ID, its own queue, state, active device and controllers.
- A device is in at most one session at a time. It can join and leave by hand from the device popover.
- A setting, synced across the account, chooses how a device meets a session that is already running: **Join automatically** (default), **Ask**, or **Own session**.
- The role label on the bar: **Player** (this device makes the sound and at least one other device is in the session), **Remote** (this device controls another device's session), **Solo** (this device is alone: its own session of one, or no session yet).
- The label has a predictable size: three short words, one fixed width.

## Non-goals

- Pulling or inviting another device into a session. A device joins by its own choice (or its own setting), never because another device asked.
- Sessions across accounts, or sharing a session with another person.
- Transfer between sessions. A transfer moves playback to another device inside the same session, as today.
- Naming or renaming sessions by hand. A session is shown by what it plays and where.
- The Android client (not started). It uses the same Presentation services and follows later.

## Anti-goals (a failure even if it technically works)

- A device joined to a session without the user's consent under **Ask** or **Own session**.
- Queue, state or commands of one session reaching a device of another session.
- Two sessions making sound from the same device, or a device that is "in" a session that has ended.
- The label changing width, or saying Solo while others are in the session (or Player when nobody else is).

## Constraints

- The server holds sessions in memory only, as before: nothing about a session is stored. Pre-production: no migration, no compatibility with the one-session wire shapes.
- Repository conventions apply: no magic strings for hub names, enums named `...Enum`, "media" never "song" (this is the media player), a user-facing text goes in the resx files, logic out of Razor markup, no new CSS variables without asking.
- Playback never depends on the server (unchanged).

## Approaches considered

1. **Several live sessions per account on the server (chosen).** `LiveSessionService` keeps a map of sessions by `SessionID` instead of one per user; the device registry records which session a device is in; the hub's groups and events are per session. A solo
   phone is a real session, so another device can later join it, and the PC can see it in the list.
2. **"Leave" means playing alone; the server keeps one shared session.** Small, and covers the example. Rejected: a device playing on its own could never be controlled or joined, and the user wants each device able to have its own session. Doing it now costs
   less than doing it after the Android client is built on the one-session model.

## The design

### Sessions on the server

- A **session** has: `SessionID`, `UserID`, the member devices, the `ActiveDeviceID` (null when nobody plays), the queue and the playback state (all as today), and the idle timer. Everything the remote-playback design says about "the live session" is now said
  about one session.
- The **registry** knows per device which session it is in (or none). A session's members are the online devices that point at it. Membership is in memory.
- A device **in no session** is Solo and plays by itself, as a Local device does today. It creates its own session (of one) the first time it plays, becoming its active device. Playing alone in a session of one is exactly the old "no live session, the pressed
  device starts one".
- The hub and events scope to the caller's session: the caller's session is found from its device, not passed on every call. State, queue, delta, snapshot, command, transfer and `SessionEnded` events go only to the members of that session. `TransferFailed`
  goes to that session too.
- **New hub methods:** list the account's sessions, join a session, leave the current session. **New event:** the session list changed (pushed to every device of the account, so the popover is current). Names and message shapes follow the existing constants
  (left to the builder).
- A **session list entry** holds: `SessionID`, what plays (title and artist, as the state already has), whether it is playing, and its member devices (`DeviceID`, name, whether it is the active one). A device sees every session of its account.
- **Teardown** is as before, per session: ten minutes without activity while nothing plays. A session with no members left is torn down at once. The session of a device that goes offline keeps its place for the grace period, as today.

### Joining and leaving

- **Join(sessionID):** the device leaves its current session (if any), becomes a member of the target and a **controller** of it. It takes the session's queue and state (a snapshot), and keeps its own local copy untouched until it leaves again. If the session
  has no active device (its player left or died), the joining device is still a controller, and "Play here" on it makes it the active device, as today.
- **Leave:** the device is no longer a member. It becomes Solo and plays by itself from its local copy of the queue (the last it saw). *My call:* if the leaving device is the **active** one, it stops playing first and its queue is the local copy it keeps; the
  session lives on with the remaining members, without an active device, until someone presses "Play here" or it is torn down. A leaving controller changes nothing for the session except the member count.
- Both are always available in the popover, whatever the setting says.
- A device that **goes offline and comes back** returns to the session it was in if that session still exists, with the role it had (an active device that comes back in time keeps its place, as the grace rule says today; the "another active device that is
  playing wins" rule becomes: it wins inside that session). If the session has ended, the device is Solo and the setting does not apply (it did not just appear). *My call.*

### The setting

- `SessionJoinMode`: `Join` (default), `Ask`, `Own`. It is a **synced user setting** of the account (the user's decision), added the way `KeepQueuedItems` was (see the user-settings design), so every device of the account behaves the same. Because it is not
  per device, a device that must differ has to use Leave by hand. It lives with the other playback settings, not in the device section.
- It applies when a device **registers** (connects or reconnects without a session to return to) and when a Solo device **starts playing** while a session of the account is playing:
    - A **candidate** is a session of the account whose active device is online.
    - **Join:** with no candidate the device stays Solo. With **one** candidate it joins it as a controller at once. With **two or more** candidates (for example two solo sessions already running) it is **asked**: the prompt lists each candidate (player name
      and what plays) with a **Join** button, plus **Stay solo**. *The user's rule.* When it starts playing and one candidate is playing, it joins that one and the command goes to its active device, as "Pressing play on a device" says today; with several, the
      prompt comes first.
    - **Ask:** the prompt always appears when there is at least one candidate, even with just one: the same list, **Join** per candidate and **Stay solo**. The only difference from Join is that a single candidate is not joined without asking.
    - In both, staying solo is remembered until the device connects again, so the prompt does not repeat for every state push. Pressing play while the prompt is open or declined plays on this device alone. A candidate that appears later (someone else starts
      playing) does not prompt; the device finds it in the popover's **Other sessions**.
    - **Own:** the device never joins by itself and plays on its own session.
- The setting never removes a device from a session it is already in; only Leave does.

### The role label and the popover (Windows app)

- The bar's device button shows one word: **Solo**, **Player** or **Remote**, in one fixed width (a small `min-width` on the label sized for the widest of the three in the current font; the exact value is the builder's, it is not a new CSS variable unless the
  builder asks first). A small window hides the word as today; the word is then the tooltip.
- Roles come from the session membership: no session or a session of one → Solo; active device with at least one other member → Player; any non-active member → Remote. A session whose player is gone: its controllers show **Remote** with the status "no player"
  as the bar already shows for a stopped session.
- The popover (the existing device picker, extended):
    - One **list of sessions**, the device's own first and marked as this one. Each session shows what it plays and, inside it, its member devices (the active device marked "(Active)", in bold, and with the playing indicator; the "(this device)" mark is
      dropped, the user finds it says little).
    - A session other than the device's own has a **Join** button.
    - In the device's own session, a ghost icon button on each other device moves playback to it, shown only when the session holds more than one device (the active device shows the playing indicator in its place); the rows are not clickable; a device inside
      another session is not a transfer target. The own session has a **Leave** button when it holds more than one device, or when its player is another device.
    - A device that is Solo with no session yet shows no own entry, only the other sessions.
    - The session setting (the three modes) is not in the popover; it is with the playback settings.

## Left to the builder

- Hub method, event and message names and shapes; how groups map to sessions; the order in which join, leave and register notifications are published so a device never sees another session's state.
- The prompt shared by **Ask** and **Join** with several candidates (a dialog, since it lists sessions; follow what the app already uses), the wording of the new texts (resx), and the exact fixed width of the label.
- How the existing client services split: `RemotePlaybackService` holds `_activeDeviceID`, `_deviceList` and `_hasSession` for the one session today; it gets a session ID, the session list and the join/leave calls.
- How `PlaybackRoleEnum` (`Local`, `Active`, `Controller`) maps to the label (Local → Solo); renaming the enum values is allowed if it reads better.
- A cap on sessions per account for safety (suggested: the number of online devices, since a session needs a device).
- Updating the remote-playback design with a short note that points here.

## Test notes

Unit tests with fakes for: two sessions of one account that do not see each other's state, queue, edits, commands or transfer; join (queue and state snapshot arrive, the old session loses the member); leave as controller and as active device; a session with no
members torn down; the three settings at register and at first play (**Join** with zero, one and two candidates; **Ask** with one); the prompt not repeating after "Stay solo"; reconnect into a session that still exists and into one that has ended; teardown per
session with `FakeTimeProvider`; the role mapping (Solo, Player, Remote) as members join and leave. An integration flow with three hub clients on one account: two share a session while the third plays its own, the third joins and leaves, and one device of
another account sees nothing.

## Built

- **Server:** `LiveSessionService` keeps a map of sessions by `SessionID`; the registry records the session of each device (`RegisteredDevice.SessionID`) and no longer publishes anything. Every session notification carries the `SessionID` and its handler
  pushes to that session's connections only; `SessionListChanged` (replacing `DeviceListChanged`) goes to every device of the account. The list holds the sessions that have an online member, and is published only when membership, active device, `IsPlaying`,
  title, artist or album changes, never for routine progress.
- **Hub:** `RegisterDevice` returns the session list. New `JoinSession(sessionID)` (returns false for an unknown or ended session, or one of another account) and `LeaveSession()`. A device that registers with no session is put back in the one it dropped from
  if it is still inside the grace period (`DroppedMemberMap`). `Transfer` takes the caller's own device, so a transfer can only go to a member of the caller's session.
- **Ended-session rule:** a session ends when its last member leaves, when every member dropped past the grace period, or by the idle teardown; `SessionEnded` is published before membership is cleared so the members still get it. A leaving active device stops
  being active and the session lives on for the others.
- **Report:** `AlbumID` is part of the player state report and the state, so the session list can show the album art.
- **The setting:** `SessionJoinMode` (`Join`, `Ask`, `Own`; default `Join`) is an ordinary synced user setting, in the playback card of the settings page. The server never reads it. The client decides after `RegisterDevice` returns
  (`SessionJoinChoice.Decide`): a candidate is a session with an active member that does not hold this device; once a device has stayed solo it is not asked again until it reconnects.
- **Client:** `RemotePlaybackService` holds the session list, the own session and the join decision; `DeviceList` is now the members of the own session (so the Android app compiles unchanged). `PlaybackControlService.JoinSession` and `LeaveSession` pause the
  player first when this device is the active one.
- **Windows UI:** the bar label (Solo, Player, Remote), the popover with "Your session" and the "Other sessions" dialog work on real data; the join prompt (`SessionJoinPrompt`, mounted in `AppLayout`) reuses the dialog with its own title and a "Stay solo"
  button.
- **Not done:** the setting UI and the picker are compile-checked only, not seen running. Android has not been touched beyond keeping it compiling.
