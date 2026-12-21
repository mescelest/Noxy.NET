# Deploy tool: the Runs page

Status: design, awaiting approval. Changes `2026-12-18-deploy-tool-design.md` (the log panel at the bottom and the checklist under the cards). Independent of `2026-12-21-deploy-item-filter-design.md`; either can be built first.

## Intent

Today a run shows up in two places on the page you started it from: a checklist under the cards and a log panel along the bottom. The page is then half action, half output, and the output of one run is replaced by the next. The owner wants the target pages to
be only
about what can be done, and one page for what is going on or has gone on.

## Goals

- A **Runs** page, with one **tab per run**. A tab shows the run's steps (the checklist) and its log, and can be closed.
- Starting a run opens its tab and goes to the Runs page. A run that ends keeps its tab, so the output can be read, until it is closed.
- **General actions** (Restart, Show the live log) leave the cards and go to the header of the target page, beside "Check status". The cards are for the things with options: Update, Set up, the installers.
- The log panel at the bottom and the checklist on the target pages are removed.

## Non-goals

- Running two deploys at once. One deploy at a time stays app-wide (two could stop the same service or build into the same scratch folder).
- Keeping runs after the app is closed, or a run history on disk. Tabs live for the session.
- Searching or saving the log (the base spec's "copy or save to a file" stays as it was: not built).

## Anti-goals

- A closed tab that leaves its run going in the background with nothing to show for it.
- A live log that stops a deploy from starting, or a deploy that cannot start because someone left a live log open.
- The sudo or SSH password in a tab (the existing masking applies to every tab).

## Approaches

- **A. A list of runs in the state, a tab per entry (chosen).** `RunState` holds a list of runs, each with its own steps, lines and result, and the id of the selected one. Reducers act on the run named in the action.
- B. One run in the state as now, and the page keeps finished runs as copies. Smaller, but a live log and a deploy running together would not fit, and the copying is a second place for the truth.

## Design

### Runs and tabs

- `RunState` becomes `{ RunList, SelectedID }`; a `RunView` is what `RunState` is today (name, steps, lines, result, message) plus an ID, a kind (Deploy or Stream) and whether it is going. Every run action carries the run's ID.
- Route `runs`, a sidebar link under Settings' neighbour ("Runs", with a badge when one is going). The page is a `TabSet` of the runs, newest last; each tab has a close button. Closing a run that is going cancels it first (as the Cancel button does: between
  steps; the
  database steps still run to the end, and the service is started again), then removes the tab. Closing the last tab shows an empty state ("Nothing has run yet").
- Starting an action (Update, Set up, an installer, Restart) adds a tab, selects it and navigates to `runs`. Check status does not make a tab: it is a reading, not a run, and says its result in the header.
- A tab is titled with the plan's name and a mark: spinner while going, check or cross when done, and the target ("Server · Update").
- A tab's body: the checklist above, the log below it filling the rest and scrolling to the newest line (what `RunChecklist` and `LogPanel` do today, moved into one `RunTab` component). A running deploy shows Cancel; a live log shows Stop.
- The log keeps its limits per tab (5000 lines, 2000 characters a line).
- Closing a finished tab asks nothing. Closing the window with a run going keeps today's behaviour.

### Deploys and streams

- A **deploy** (anything with steps that change something) takes the app-wide lock: while one is going, every Run button and every general action that is a deploy is disabled. One at a time, as now.
- A **stream** (Show the live log) is a run of kind Stream: it has one step, has no lock, and ends when Stop is pressed or its tab is closed. A deploy may start while a stream is open; if the deploy stops the service, the stream shows the service going down
  and coming up (and when the
  SSH channel ends with it, the tab says the stream ended). My call, so a log left open never blocks a deploy.
- Restart is a deploy (it takes the lock and makes a tab), and sits in the header only because it has no options.

### Target page header

`TargetHeader` takes the target's general actions and shows them beside Check: `[Check status] [Restart] [Live log]`, as outline buttons in the order of how often they are used. Which actions are general is a flag on `DeployAction` (`IsGeneral`), so the Magpie
server (see the
other
design) gets them for free. The cards remain a `CardGrid` of the others.

### What is removed

`LogPanel` (and its log-open and height state in the shell), the log toggle in the shell bar, and `RunChecklist` on the target pages; their parts live in `RunTab`.

## Tests

Unit, in the existing Deploy tests:

- The run reducers per run ID: a step change and a line go to the run they name and no other; the line limits per run; a finished run keeps its steps and result.
- Starting a run adds a tab and selects it; closing the selected tab selects its neighbour; closing a going run requests the cancel.
- The lock: a second deploy is refused while one is going; a stream does not take it; a deploy starts while a stream is open.
- The cards of the server no longer include Restart and Live log, and those two are marked general.

By hand: start Update and watch it in its tab; start a live log, then an Update; close a running tab; two tabs side by side; the header buttons while a run is going.

## Left to the builder

The tab component (the shared `TabSet` may need closeable tabs; if it cannot, a Deploy-local one), the look of the badge and the marks, the texts, and where the run starts and the navigation happen (the run service is the natural place).

## Built

Status: built and compile-checked; the look is unchecked (no way to drive the MAUI window from the CLI). 5649 of 5650 unit tests pass; the one failure is the MediaPlayer's `ParameterRuleTest` (`Playlist.razor`), which failed before this work.

- `RunState` holds `RunList` and `SelectedID`; every run action carries the run's ID and an action for a closed run changes nothing. `RunState.IsRunning` is true only for a running deploy, so the existing buttons keep waiting on deploys alone.
- `RunService` keeps one lock for deploys (`DeployPlan.Kind == Deploy`), none for a stream, a log buffer per run, `Started` (the layout navigates to `runs`), `Cancel(id)`, `CancelAll()` (the window's close guard) and `Close(id)` (cancel, then the tab goes).
- `Components/Runs/`: `Pages/Runs` (page body, empty state), `RunTabList` (own tab strip driven by the state, with close buttons and arrow keys; the shared `TabSet` keeps its own selection and has no close button), `RunTab` (steps, result, scrolling log,
  Cancel
  or Stop). A "Runs" link with a dot while a deploy runs sits above Settings in the sidebar.
- `DeployAction.IsGeneral` marks Restart and Show the live log; the target header shows them beside Check status, the cards show the rest. A stream is never disabled by a running deploy.
- Removed: `LogPanel`, `RunChecklist`, the shell's log state and the texts only they used.
- Calls: a tab is titled with the plan's name; there is no clear-log button (closing the tab does it); Detect and key setup also open a tab and go to Runs.
- Known and left: after a run ends, the panel that started it reads the status once more even when the user has gone to the Runs page (a wasted SSH call, not a fault).

## Changed afterwards

- The status is read when a target page opens, and again when the server settings change. It is read over a session of its own that cannot open a dialog (`DeployWorkspace.ReadStatusQuietly`); the server is only asked when it is trusted and a key file is
  chosen. The Check button is now a refresh icon beside the status, and that one may ask for a password. The status shows as an icon only (tick, cross or question mark); its words and address are the hover text.
