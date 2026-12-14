# Handoff: a reconnecting device's queue can be overwritten by an old one

Status: fixed (2026-12-14), not tried in the running apps. The first fix is in `58c3fd53`; the rest is not committed.

## Symptom

`FrontendRemotePlaybackFlowTest.TheLaptopLosingTheHub_...` failed intermittently, at two different waits.

## Causes and fixes

1. **The laptop advanced but never played** ("the laptop to advance by itself"). A tag write arriving while one song gave way to the next took the new one for a paused file. Fixed in `PlayerService.ReleaseForWrite`.
2. **The old queue replaced the laptop's own** ("the phone to hold the laptop's queue"). The server pushed the queue before answering `RegisterDevice`, and the client could handle the push after the answer. The queue and state are now part of the answer (`ResponseRegistration`).

## To do

- Update the server and both apps together: an old app cannot read the new answer.
- Try reconnecting on real devices.

## Test helper

`HubClient.Settle` cleared events before the pushes sent ahead of the call had been handled. It now waits 100 ms first. This is timing based, so a very loaded machine could still trip it.

## Other flaky integration tests seen earlier (not investigated)

`TransferMovesPlaybackWithQueueAndPosition`, `ADeletedPlayingMediaFile_FinishesThenPreviousSkipsIt`, `PlayNextAndAddToQueue_PlayBeforeTheRestOfThePlaylist_InTheRightOrder`, `ThePlayerQueue_PlaysTwoMediaFilesInOrder_AndPrefetchesTheThird`. None of them failed in the last 10 full runs.
