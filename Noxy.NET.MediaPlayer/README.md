# Noxy Media Player

A media player with its own server, for Windows and Android.

## Accounts

Accounts are on the login server (`Noxy.NET.Accounts/README.md`): add the media player there as an app with the key `mediaplayer` and a secret, and give the media server the same secret, kept outside the repository:

```
dotnet user-secrets set "Accounts:Secret" "<the app's secret>" --project Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.API
```

In Development the server looks for the login server at `http://localhost:5194/apps/mediaplayer`.

A deployed server takes `Accounts__Address` (ending in `/apps/mediaplayer`) and `Accounts__Secret` in its env file, `/etc/mediaplayer.env`; the deploy tool's setup writes them. Set `Accounts__PublicAddress` too when the server reaches the login server by another address than the apps do.

Who may sign up, who has which role and who may invite are set on the login server, with Noxy Admin, and invite mails are sent from there. Signing in with Google needs the media player's Google client ID in the login server's `Google:ClientIdList`.

The server's own administrators (the login server's Administrator role for this app) can turn genre suggestions on in the app's settings.

While the login server cannot be reached nobody can use the server, but songs already downloaded to a phone still play.
