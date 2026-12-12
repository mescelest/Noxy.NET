# Handoff: a reconnecting device's queue can be overwritten by an old one

Status: partly fixed, still open (2026-12-12). Nothing is committed.

## Symptom

`FrontendRemotePlaybackFlowTest.TheLaptopLosingTheHub_StillPlaysAndAdvancesItsQueue_AndOnReconnecting_WithNoOneElsePlaying_BecomesActiveAgainWithThatQueue` fails intermittently ("Timed out waiting for: the phone to hold the laptop's queue"), about 2 of 5 runs before the fix and 3 of 8 after it. It also fails with the session fix (`ReleaseActive`) disabled, so it is older than that.

A state dump of a failing run: the laptop is active and playing in the right session, but its queue is back at the first song (A), while the phone has the second (B) the laptop had advanced to.

## What was ruled out

- Auto-join racing the claim. A reconnecting device is only offered sessions where a device is active (`SessionJoinChoice.CandidateList`), and here nobody is. Delaying the join, or the claim, by a second does not make the test fail.
- So a single "join and claim" call would not have fixed this. (It may still be a good design, but it is not this bug.)

## Cause 1 (fixed, uncommitted)

`RemotePlaybackService.Register` applied the queue the server pushed while registering whenever someone was active, including the registering device itself after a claim made before the answer was handled. It now applies it only when `Role == Controller`. Test: `RemotePlaybackServiceTest.TheQueuePushedWhileRegistering_IsNotTaken_WhenThisDeviceIsTheActiveOneByThen` (failed every time before).

## Cause 2 (found, not fixed)

The old queue can also arrive after registration has finished (SignalR can hand the registration answer back before the push that was sent ahead of it). It then takes the normal path, `OnQueueSnapshot` to `Enqueue(ApplySnapshot)`, and replaces the playing device's own queue. A trace of one run showed it: `APPLY rev=1 cur=<A> role=Local` right after the laptop's `CLAIM` (rev 2, current B). That run still ended with B, so I did not prove this is what fails the test; the failure message of a traced run was not captured.

## Ideas

- Ignore a snapshot older than the held queue, as `ApplyDelta` already does. Risk: `QueueRevision` starts over when a session ends, so a legitimate queue of a new session could be ignored. Would need to be limited to the same session.
- Have the server stop pushing the session to the registering device before its answer, and put it in the answer.
- First, catch a failing run with its assertion message and the trace together. The trace needed was: where `ApplySnapshot`, `SnapshotIn`, the claim and its result happen, per device.

## Other flaky integration tests seen (not investigated)

`TransferMovesPlaybackWithQueueAndPosition` (expected 20s, got 0s; asserts the position right after waiting for the roles to flip, so it may be a test that does not wait for the right thing), `ADeletedPlayingMediaFile_FinishesThenPreviousSkipsIt`, `PlayNextAndAddToQueue_PlayBeforeTheRestOfThePlaylist_InTheRightOrder`, `ThePlayerQueue_PlaysTwoMediaFilesInOrder_AndPrefetchesTheThird`. All fail with and without the changes of this session.
