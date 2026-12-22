# Google sign-in in Magpie

## Why

The server's owner signs in with the administrator email through Google and needs no setup key: Google has verified the address.

## Approaches

- **Reuse MediaPlayer's Google registration (picked).** Nothing new to set up in Google Cloud Console; Google's screen shows one app name for both.
- A registration of its own: its own name on Google's screen, but it has to be created and a second client secret kept.

## Built

- The browser sign-in is `GoogleSignInService` in `Noxy.NET.Shared.Windows`; `IGoogleSignInService` and `PkceChallenge` are in `Noxy.NET.Shared`.
- Magpie's sign-in form has a "Sign in with Google" button. An invite code is sent with it when "Create a new account" is ticked.
- Both Windows apps copy `google.local.json` (git-ignored, in the MediaPlayer Windows app's folder) next to the app.
- Each app has its own `Resources/Raw/sign-in-complete.html`.
- Magpie's API lists the Windows client ID in `Google:ClientIdList`.
- Email and password sign-in are unchanged.
