# Phone: type a server address without http or https

## Intent

Typing a server address on the phone is fiddly. The user types only the address; the app works out whether it is `https` or `http`.

## Goals

- `192.168.1.210:5000` or `music.example.com` is enough.
- The field shows which address was found: "Server found at http://192.168.1.210:5000".
- The phone shows its web address keyboard: no capitals, no autocorrect.
- A password is never sent over `http` unless the server is on the home network or the user typed `http://`.

## Non-goals

The Windows app (it can use the same logic later), finding servers on the network, guessing a port.

## Approaches

1. **A dropdown for `https`/`http` beside the field.** Always visible which is used, but the user has to set it correctly.
2. **No dropdown, the app finds it (chosen).** One thing less to choose.

## Design

- A text **with** `://` is used as typed, as today.
- A text **without** it means `https://` + text, and also `http://` + text when the host is local: `localhost`, a private, link-local or `100.64.0.0/10` IP address, a name without a dot, or a name ending in `.local`, `.lan` or `.home.arpa`.
- Both are asked at the same time (`GET /Auth/Status`, as now). `https` wins if it answers; else `http`.
- Until one answers, and when none does, the address in use is the `https` one, so nothing goes out unencrypted by guess. A sign-in tapped before the check has finished may therefore fail once on an `http` server.
- The field keeps what the user typed. The full address is what is used and saved, so the saved list shows it with `http://` or `https://`.
- The logic sits in `Presentation`, beside the address check, so both apps can share it.

## Testing

Unit tests: which addresses a text stands for (local and public hosts, typed scheme, invalid text), and which one is taken for each mix of answers. By hand on the phone: a home address without a scheme, one with, and a wrong one.

## Left to the builder

Names, and how the keyboard type reaches the shared input.

## Built

Built as designed, on 2026-12-14: `ServerAddressCandidates` and `ServerAddressCheck.Find` in `Presentation`, used by the phone's `ServerField`. Windows still uses `Check`. Not checked by hand on the phone.
