# Mailed invite codes (stage 1 of accounts and mail)

## Why

Today an invite code has to be passed on by hand. Whoever hosts a server should be able to give it an SMTP account and have the
code mailed to the person invited. Without one, the server works as it does today.

## The larger plan

Each stage gets its own spec, in this order:

1. SMTP sending and mailed invite codes (this document).
2. "Noxy Admin", a small Windows app for user management (users, roles, registration). Inviting stays in the apps.
3. Password reset by code. With SMTP the server mails the code; without, it is made in the user list by someone holding a new
   `ResetPasswords` right, who cannot make one for an administrator or for anyone with rights they lack.
4. Email verification for password sign-up on an open server with SMTP.

## Goals

- Creating an invite mails its code to the invited address, for the media player and Magpie.
- The inviter is told whether it was sent. The invite exists either way and the code can still be copied.
- No SMTP settings: nothing changes.

## Non-goals

- A mail server of our own, or a mail client.
- Links in mails that open an app or a web page: the code is typed in.
- Resending an invite, editing mail text, HTML mails, other languages, a send queue or retries.

## Approaches

- **SMTP with MailKit (picked).** Works with any provider; one new package.
- **SMTP with .NET's `SmtpClient`.** No package, but Microsoft advises against it for new code.
- **A provider's HTTP API.** Ties everyone who hosts a server to one provider.

## Design

### Settings

A `Mail` section, set in the server's secrets file (`/etc/<service>.env`, as `Mail__Host` and so on). The deploy tool is
unchanged: it keeps an existing secrets file.

| Setting                | Meaning                                                                                                      |
|------------------------|--------------------------------------------------------------------------------------------------------------|
| `Host`                 | The SMTP server.                                                                                             |
| `Port`                 | Default 587. Port 465 connects with TLS from the start; any other port requires STARTTLS. Never unencrypted. |
| `Username`, `Password` | Both or neither.                                                                                             |
| `From`                 | The sender address, for example `noreply@celest.dk`.                                                         |
| `ServerAddress`        | Optional. Written in the mail so the person knows what to type in the app.                                   |

All empty means mail is off. Anything set without `Host` and `From`, or a username without a password (or the reverse), stops the
server at start, naming what is missing.

### Sending

- Creating an invite saves it, then sends, within the same request. A send gives up after 10 seconds.
- A failed send never fails the request or removes the invite. The reason is logged; the code and the password never are.
- The response gains the outcome: `NotConfigured`, `Sent` or `Failed`.
- Sending sits behind an interface in the shared accounts code, so the later stages use it too.

### The mail

Plain text, in English. It names the app (media player or Magpie), gives the code, says how long it works (as a length of time,
so time zones do not matter), gives the server address if set, and says to ignore the mail if it was not expected.

### What the inviter sees

| Outcome         | Media player (Windows and phone)                                                                   | Magpie                                          |
|-----------------|----------------------------------------------------------------------------------------------------|-------------------------------------------------|
| `NotConfigured` | As today.                                                                                          | As today.                                       |
| `Sent`          | Success message naming the address.                                                                | "Sent to <address>", with the code still shown. |
| `Failed`        | Error message: the invite was made, but the mail was not sent; copy the code and send it yourself. | The same, with the code shown.                  |

### Documentation

Magpie's README, and a new short one for the media player (it has none), say how to set mail up, and that the sender's domain must allow the provider to send for
it (SPF and DKIM records), or mails are likely to be marked as spam or refused.

## Left to the builder

Which project holds the MailKit sender (a client that references a server's application layer must still build), the names, the
exact wording within the above, and how the send is faked in tests.

## Checked by hand

Sending through a real provider, and the look of the messages in the three apps.

## Built

2026-12-24. As designed, with these additions:

- MailKit 5.2.0; `SmtpMailSender` in `Noxy.NET.Shared.Server`, behind `IMailSender`, which the later stages can use.
- `AddAccounts` takes the app's name for the mails. The response carries the address as well as the outcome.
- An address that comes with a name (`Jane <jane@example.com>`) is stored as the address alone.
- Magpie closes the invite form and drops the previous code while an invite is being made, since sending takes time.
- The media player has a new `README.md`.

5919 unit and 888 integration tests pass; the media player (Windows and Android) and Magpie build. **Not checked:** sending
through a real provider (no test reaches a successful TLS send), and the look of the messages in the three apps.

Left as they are:

- A `From` with a space in its domain passes the start check, and then every send fails.
- Mail settings are read outside the sender's error handling, which matters only if they are kept in a reloadable settings
  file and broken while the server runs.
- The READMEs suggest double quotes for a password; one containing `\` or `"` needs single quotes.
