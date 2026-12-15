# Server address: autosuggest input and a tidier dialog

## Intent

Getting onto a server takes too many clicks, and the dialog looks older than the rest of the app. A new server should be added by typing its address and signing in. The cogwheel dialog is only for managing servers already saved.

## Goals

- The select in `ServerPicker` becomes the shared autosuggest input (`InputGroupAutosuggest` / `InputElementAutosuggest`). It suggests the saved servers as you type; picking one switches to it.
- A typed address is checked as you type: the app asks the address whether a Noxy MediaPlayer server answers, and shows the result next to the field.
- A typed address is saved to the list and kept as the one in use only once a sign-in or sign-up (email or Google) has succeeded on it.
- The dialog lists the saved servers as rows like those of `MetadataCheckList`: whole-row hover highlight, click a row to switch to it and close. Edit and Delete are in a hover-only `RowMenuButton` (⋮) and the right-click `ContextMenu`, like
  `MetadataItemList`.

## Non-goals

- Server names, per-server sessions, or a status for each saved server in the list.
- Using the dialog after sign-in (the picker is still only on the login screen).
- Blocking the sign-in buttons on the check result. The check informs; a wrong "unreachable" must not lock the user out. *(my call)*

## Design

**Backend.** One anonymous endpoint, `GET /Auth/Status`, returns a small fixed body that identifies this server (for example `{ "name": "Noxy.NET.MediaPlayer" }`), so any other web server answering on that address is not taken for ours. No other API change.

**Storage (`IServerAddressStorage`).** The address in use can be a *trying* address that is not in the saved list.

- `TryAddress(address)`: normalises it (throws `ArgumentException` for an invalid one, as `SetAddress` does) and makes it the one in use without saving it.
- `ConfirmAddress()`: adds the trying address to the list and keeps it in use. No-op when the address in use is already saved.
- A trying address is dropped on the next app start and when another address is chosen. `Changed` fires on each change as today.
- `SetAddress` stays for the dialog (switching to a saved server). The dialog's add row and `+` button are removed.

**Check.** `IAuthApiClient` gets `Probe(string address, CancellationToken)`: calls `GET {address}/Auth/Status` with a short timeout and returns whether the answer is ours. It takes the address as a parameter, not from the storage, so checking never changes the
address in use. The picker debounces typing (about 500 ms *(my call)*), cancels the previous check when the text changes, and does not check an invalid address (shows the invalid-address text instead). Result states: checking, reachable, not reachable, shown
as a small line next to the field with the same wording and icons as the header's connection status.

**Sign-in.** When the field holds an address that is not saved, the picker calls `TryAddress` before the login code runs. `SessionService` calls `ConfirmAddress()` after a successful sign-in, sign-up or Google sign-in, in one place. A failed attempt leaves the
list as it was.

**Dialog rows.**

- Row: the address as an `Ellipsis` (full address, since this is where addresses are managed), a `check` icon in a leading cell for the one in use *(my call)*, and the `RowMenuButton` in a trailing track.
- Click: `SetAddress`, `OnChanged`, close.
- Edit (menu): the row turns into the input with cancel and save, as today; saving keeps the dialog open.
- Delete (menu): `ContextMenuItem.Item(…, isDestructive: true, icon: "delete", confirmText: AppTexts.ConfirmActionAgain)`. This replaces the custom two-step button, so `ServerManageDialog.razor.js` and its watcher are removed.
- Empty state: a line telling the user to type an address in the field and sign in.
- No new CSS variable.

## Approaches

- **Where a new address is saved.** Saving first and removing on failure was rejected (the list flickers, and a crash mid-attempt leaves a bad server saved). A trying address in the storage was chosen.
- **The row list.** Building a new list component was rejected; the existing row pattern, `RowMenuButton` and `ContextMenu` are reused.

## Left to the builder

- Whether the row markup is shared with `MetadataCheckList` or only matches it.
- How `InputGroupAutosuggest` takes the suggestion list and a free-typed value (read the component first; extend it in the shared library only if it cannot).
- Keyboard use (Enter in the field, Enter on a row, the ⋮ button reachable).
- Texts for the check states and the empty state.
- Tests: `TryAddress`/`ConfirmAddress`, `Probe`, the debounce and cancel, and the dialog behaviour.
- The Android app reuses the storage and `Probe`; its own server screen is part of its plan, not this one.

## Built

Built as designed (`ServerAddressCheck`, the server status answer, the address states). **Open:** not checked by hand.
