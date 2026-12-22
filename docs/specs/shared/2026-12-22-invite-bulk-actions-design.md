# Resend, revoke and delete invitations, one or many

Date: 2026-12-22. Status: waiting for approval.

## Intent

An invitation that has expired, been revoked or been used stays in the list for good: the only action is Revoke, and only on a waiting one. The owner wants to clear invitations away, send one again, and do either to
several at once.

## Goals

- Resend, revoke and delete, on one invitation or a selection.
- In all three invitation lists: media player Windows, media player Android, Magpie.
- "Invited by" stays visible for an account after its invitation is deleted.

## Non-goals

- Sending email. The inviter still passes the code on by hand.
- Multi-select in other lists.
- Automatic clean-up of old invitations.

## Actions by status

| Status  | Resend | Revoke | Delete | Copy (if the app knows the code) |
|---------|--------|--------|--------|----------------------------------|
| Waiting | yes    | yes    | no     | yes                              |
| Revoked | yes    | no     | yes    | no                               |
| Expired | yes    | no     | yes    | no                               |
| Used    | no     | no     | yes    | no                               |

**Resend** keeps the same invitation. It gets a new code, so the old one stops working, and its revoked mark is cleared. It lasts as long as it did originally (`TimeExpires - TimeCreated`); if the server config no longer
allows that length, the default is used. `TimeCreated` is set to now, so the "Invited" column shows when it was last sent and the length can still be worked out next time.

**Delete** removes the row. It cannot be undone.

## Approaches

- **A. One request per action with a list of ids (chosen).** The server applies the action to the rows that still allow it. One row is a list of one.
- **B. One request per invitation.** Smaller server change, but a dropped connection leaves some done and some not, and each client has to handle it. Not chosen.

## Server (shared by both apps)

- Three commands, each taking the ids and the caller: resend, revoke, delete. Revoke replaces the single-id command.
- A row that does not allow the action, or no longer exists, is skipped without an error. The app reads the list again afterwards.
- Only the caller's own invitations are touched. Today revoke does not check this, so anyone allowed to manage invitations can revoke another's by id.
- The status condition is part of each write, as `TryRevokeInvite` does now, so an invitation used a moment earlier is not revoked or resent.
- Resend answers with the id, code and expiry of each invitation it renewed. Revoke and delete answer with no content.
- Endpoints, all `POST` with `{ "idList": [...] }`: `Admin/Invites/Resend|Revoke|Delete` in the media player, `invites/resend|revoke|delete` in Magpie. The single-id revoke endpoints are removed.

## Invited by

- `User` gets `InvitedByUserID` (nullable, no foreign key), set at sign-up from the invitation's creator, by email and with Google.
- The media player's Users page reads it instead of going through the invitation.
- `InviteID` stays as it is. It may point at a deleted invitation, which nothing needs.
- A migration in each app. Accounts that exist already are not filled in and show "System".

## Codes

The server stores only a hash, so a code can be copied only in the run of the app that made or resent it. Copy on a selection puts one `email: code` line on the clipboard for each selected invitation whose code is known. Magpie
keeps codes in memory the way the media player does.

## Screens

On every screen an action is offered for the selection when at least one selected row allows it, and applies only to those. The selection is kept after an action, so Resend can be followed by Copy; rows that are gone drop out of
it. Revoke and Delete must be pressed twice. So must Resend when a waiting invitation is among those it applies to.

**Media player, Windows.** A checkbox column with select all, as the song tables have. With something selected, a bar above the table holds the actions with their counts:

```
3 selected   [Copy (1)] [Resend (2)] [Revoke (1)] [Delete (2)]
[x] Email              Status     Invited      Expires       ...
[x] a@example.com      Waiting    22 Dec       29 Dec
[x] b@example.com      Expired    1 Dec        8 Dec
```

Every row now has its menu, with the entries its status allows. Right-click on a selected row acts on the selection, on any other row on that row. With a search active, only rows that are shown are acted on.

**Media player, Android.** The select mode the queue and playlists use: the checklist button in the header, then tap cards to tick them, with Copy, Resend, Revoke and Delete as icon buttons in the header. No counts, for lack of
room. Android's back leaves the mode. Outside it, each card's menu has the entries its status allows.

**Magpie.** A checkbox on each row and select all. The actions with counts sit above the list and replace the Revoke button on each row.

## Errors

A failed request shows the usual error message and leaves the selection as it was, so it can be tried again.

## Tests

- Server: each action against each status; another user's invitation is left alone; the old code is refused after a resend and the new one works; sign-up stores the inviter; "Invited by" survives deletion.
- Apps: which actions a selection offers and their counts; the copied text.

## Left to the builder

Names of types and components, how `SelectedRows` on Android is widened from "remove" to several actions, and the wording of new texts.
