# Noxy Media Player

A media player with its own server, for Windows and Android.

## Email invites

The server can email each invite code to the person invited. Without these settings it sends nothing, and you pass the code on yourself.

Add the lines to the server's secrets file, `/etc/mediaplayer.env` (the name follows the service name you set up with):

```
Mail__Host=smtp.example.com
Mail__Port=587
Mail__Username=you@example.com
Mail__Password="your SMTP password"
Mail__From=noreply@example.com
Mail__ServerAddress=https://music.example.com
```

- `Mail__Host` and `Mail__From` are needed. `Mail__Username` and `Mail__Password` go together, or are both left out.
- `Mail__Port` is 587 unless your provider says otherwise. 465 connects with TLS from the start; any other port must support STARTTLS. Mail is never sent unencrypted.
- `Mail__ServerAddress` is optional: it is written in the mail so the person knows what to type in the app.
- Put a password with spaces or `#` in double quotes.

Then restart the server: `sudo systemctl restart mediaplayer`. It does not start if the settings are only half filled in, and its log (`journalctl -u mediaplayer`) says what is missing.

Your sender's domain must allow the provider to send for it: add the SPF and DKIM records the provider gives you to the domain's DNS. Without them the mails are likely to be marked as spam or refused.
