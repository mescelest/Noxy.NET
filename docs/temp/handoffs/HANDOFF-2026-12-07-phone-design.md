# Handoff: phone design pass, next up the Library

## State
- Design pass on the Android app, screen by screen: change, build, install on the user's phone, screenshot, report briefly.
- Done: Home, navigation (header, sidebar, bottom bar), full player and its menu, lyrics, sessions, audio output (phone and Windows), app name NoxyPlayer.
- Nothing is committed (the user commits); new files are `git add`ed. 4492 unit tests pass.
- Specs: `docs/specs/mediaplayer/2026-12-07-phone-{home,navigation,player}-design.md`.

## Next
- The Library on the phone. Start by asking what the user wants changed.

## Open
- Not tried on a device: empty-queue play next / add to queue; the player menu's actions; lyric tap as remote; output switcher; Windows output picker.
- Later: the lyrics editor link opens existing lyrics or a "create new" editor; the song page is not finished.
- Close-out not yet agreed: "Built" sections in the phone specs, delete `docs/temp/plans/2026-12-07-phone-home.md` and its ledger.

## Working on the phone
- Build from a scratch folder holding a `global.json` for SDK 10.0.404: `dotnet build <AndroidApp csproj> -t:Install`.
- adb: `C:/Android/sdk/platform-tools/adb.exe` (`export MSYS_NO_PATHCONV=1`), package `com.noxy.net.mediaplayer`, launch with `monkey -p <package> -c android.intent.category.LAUNCHER 1`.
- Check the app is in front before driving it. WebView DevTools: forward `localabstract:webview_devtools_remote_<pid>`.
- Do not unlock the phone, start music or press destructive actions.
- The server is the user's own and is reachable over mobile data too; the PC reaches it on the home network.
- Tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`.
