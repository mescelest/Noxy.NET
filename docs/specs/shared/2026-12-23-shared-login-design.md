# One login for the desktop apps

## Intent

The game should sign in the way the media player does: server picker, saved servers, Google, sign in and sign up. One copy of it, so a fix or a restyle reaches every app.

## Goals

- The media player's Windows login screen lives in a shared library and is used by the media player and the game.
- The media player looks and behaves as before. Its saved servers and signed-in session survive the update.
- The game accepts only game servers, and keeps its own server list and session.

## Non-goals

- Moving Magpie to it (later).
- Changing the phone's login screens. The Android app only follows the moved types.
- Restyling or adding login features.

## Approaches

1. **A shared library (chosen).** One login to maintain. It changes a working app, which has to be checked by hand.
2. **Copy it into the game.** Quicker and leaves the media player alone, but the two copies drift apart.

## Design

A new Razor class library, `Shared/Noxy.NET.Shared.Client`: the client side of the shared accounts.

**Moves there from the media player**

- Screen: `Login`, the sign in and sign up forms, `ServerPicker`, `ServerAddressIcon`, the manage servers dialog, the invite and setup key dialog, `RowMenuButton` (the media player's lists use it from there too), with their styles and texts.
- Logic: the session service (refresh, offline session, Google), the auth API client, the address check and address parsing, `SignUpFailure`, the form models, and the interfaces and enums these need.
- The saved server list: the logic moves; each app gives it a small key and value store over its own preferences. The media player keeps its preference keys.

**What each app supplies**

- Its name, shown on the screen.
- The server name that the address check and the server's status answer must agree on.
- Its preference and secure storage keys.
- What happens after a sign-in (the media player connects and goes to the library; the game loads the grid).

**The game**

- Its sign-in form, account state and the sign-in half of its server client are deleted, with their tests. The game calls then take the access token from the shared session.
- An answer from an earlier session is still ignored, now told by the session's change event.

## Testing

The media player's existing tests for the moved code follow it and must stay green, as must the full unit and integration suites. Both Windows apps and the Android app must build. The look and the flow cannot be driven from the command line: check by hand in
the media player that the saved servers are there and that it is still signed in, then sign out and in; and the same screen in the game.

## Left to the builder

Folder and type names, how the app's values are passed in, and which texts stay behind.

## Built

Built on 2026-12-24 as designed, in `Shared/Noxy.NET.Shared.Client`.

- The media player's tests for the moved code stayed where they were; the storage, which changed shape, has new tests in `UnitTest/SharedClient/`.
- A sign-out while the token is being refreshed now stays signed out. The game had this; the media player did not.
- **Open:** neither app's screen has been checked by hand.

Known minor issues, not fixed:

- An old refresh can still collide with a later action: refused after the user signed out and in again, it ends the new session; timing out after a sign-out, it can restore the offline session.
- Signing out does not revoke the refresh token on the server.
- A missing `google.local.json` gives the general "signing in failed" message instead of naming the file (accepted).
- `Noxy.NET.Shared.Client` does not make an unresolved component tag (RZ10012) an error.
