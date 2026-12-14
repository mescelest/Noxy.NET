# Phone app release build Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One command builds a release NoxyPlayer APK, signed with the user's own key, and installs it on the connected phone.

**Architecture:** The Android project signs every configuration with a key kept outside the repository when that key exists. A PowerShell script creates the key once, publishes the Release APK and installs it with adb.

**Tech Stack:** .NET 11 Android (MAUI Blazor Hybrid), MSBuild, Windows PowerShell 5.1, keytool, apksigner, adb.

**Spec:** `docs/specs/mediaplayer/2026-12-14-phone-release-build-design.md`

## Global Constraints

- The key or its password never ends up in the repository. They live in `%USERPROFILE%\.noxy\android\`: `noxyplayer.keystore` (alias `noxyplayer`) and `noxyplayer.password`.
- The build still works on a machine without the key (default debug key).
- The script never uninstalls anything and never overwrites a key.
- `adb` is `C:\Android\sdk\platform-tools\adb.exe`. Application ID stays `com.noxy.net.mediaplayer`; version numbers stay as they are.
- .NET's default trimming and compiling settings; no switching them off wholesale.
- **While building this, never create the real key and never install on the phone.** Use `-KeyFolder` in the scratchpad. Creating the real key and installing are the user's steps: a build signed with the new key cannot go over the current app.
- Never commit. End each task with `git add` of the files it touched, by name. The working tree holds unrelated uncommitted work: leave it alone.

## Review Focus

- Only one of keystore and password file is there: the script stops and names the missing one; it creates nothing. (Task 2)
- No phone, an unauthorised phone, or two devices: the script says which and stops before the long build. (Task 2)
- The phone holds a build signed with another key: the script says so and stops, nothing uninstalled. (Task 2)
- A key folder with spaces in its path (a user name with a space): creating, signing and installing work. (Tasks 1, 2)
- The release app starts but reflection-based JSON is switched off by trimming: every server call would fail. (Task 3)

---

### Task 1: Sign with the user's key when it is there

**Files:**
- Modify: `Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/Noxy.NET.MediaPlayer.AndroidApp.csproj`

**Interfaces:**
- Produces: MSBuild property `NoxyKeyFolder` (default `$(UserProfile)\.noxy\android`, overridable with `-p:`). Release builds give an APK (`AndroidPackageFormat` = `apk`).

- [ ] **Step 1: Make a throwaway key** in `<scratchpad>/key folder/` (with the space): a 32-character password written **twice, on two lines**, to `noxyplayer.password` (apksigner reads one line per password from a shared file), ASCII without BOM, then

```powershell
keytool -genkeypair -keystore "<folder>\noxyplayer.keystore" -alias noxyplayer -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=NoxyPlayer" "-storepass:file" "<folder>\noxyplayer.password" "-keypass:file" "<folder>\noxyplayer.password"
```

`keytool` is under `C:\Program Files\Microsoft\jdk-*\bin`.

- [ ] **Step 2: See the check fail.** Publish and read the certificate:

```powershell
dotnet publish Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp -c Release -f net11.0-android "-p:NoxyKeyFolder=<folder>" -o <scratchpad>/apk
apksigner verify --print-certs <scratchpad>/apk/com.noxy.net.mediaplayer-Signed.apk
```

`apksigner.bat` is under `C:\Android\sdk\build-tools\<newest>`. Expected: the SHA-1 differs from `keytool -list -v` of the throwaway key.

- [ ] **Step 3: Implement** a property group conditioned on `Exists('$(NoxyKeyFolder)\noxyplayer.keystore')`: `AndroidKeyStore`, `AndroidSigningKeyStore`, `AndroidSigningKeyAlias`, and `AndroidSigningStorePass` / `AndroidSigningKeyPass` as `file:<password file>`. Set `AndroidPackageFormat` to `apk` for Release, outside that group.

- [ ] **Step 4: See it pass.** Repeat Step 2's commands: the SHA-1 is the throwaway key's.

- [ ] **Step 5: Check the fallback.** Publish again with `"-p:NoxyKeyFolder=<scratchpad>\none"` and `-o <scratchpad>/apk-none`. Expected: succeeds, and the SHA-1 is that of the debug key (`%LOCALAPPDATA%\Xamarin\Mono for Android\debug.keystore`, password `android`).

- [ ] **Step 6: Stage** the csproj. It already has unstaged changes from the .NET 11 upgrade; they are staged with it, so say so in the report.

### Task 2: The install script

**Files:**
- Create: `Noxy.NET.MediaPlayer/deploy/install-phone.ps1`

**Interfaces:**
- Consumes: `NoxyKeyFolder` from Task 1.
- Produces: `.\install-phone.ps1 [-KeyFolder <path>] [-BuildOnly] [-Adb <path>]`; exit code 0 only when it did what was asked.

Order of work, each failure ending the script with one plain sentence:

1. Key: both files there, use them. Neither, create them (Task 1 Step 1's format and command, password from `System.Security.Cryptography.RandomNumberGenerator`) and tell the user to back the folder up. Exactly one, stop.
2. Print the key's SHA-1.
3. Unless `-BuildOnly`: `adb devices` must show exactly one device in state `device`.
4. `dotnet publish` in Release, passing `NoxyKeyFolder`. The framework comes from `dotnet msbuild <csproj> -getProperty:NoxyAndroidTfm`, not a literal.
5. Unless `-BuildOnly`: `adb install -r`. On `INSTALL_FAILED_UPDATE_INCOMPATIBLE` say that the app on the phone is signed with another key, that uninstalling it removes its downloads and sign-in, and stop.

In PowerShell 5.1, `2>&1` on a native program under `$ErrorActionPreference = 'Stop'` throws; capture adb's output with that preference lowered for the call.

- [ ] **Step 1: Write the script.** Follow the style of `deploy.ps1` beside it (header comment, `Invoke-Native`).

- [ ] **Step 2: Create and build.** `.\install-phone.ps1 -KeyFolder "<scratchpad>\new key" -BuildOnly`. Expected: both files created, SHA-1 printed, APK published, exit 0. Run it again: same SHA-1, nothing recreated.

- [ ] **Step 3: Half a key.** Copy only the keystore into `<scratchpad>\half`, run with `-KeyFolder` on it. Expected: names `noxyplayer.password`, non-zero exit, folder unchanged.

- [ ] **Step 4: Devices and the other key, with a stand-in adb.** In the scratchpad write `fake-adb.cmd` that answers `devices` and `install` from environment variables, and pass it as `-Adb`. Cases and expected result (all non-zero exit, no build for the first three):

| `devices` answers | message |
|---|---|
| no device line | no phone found |
| one `unauthorized` | allow USB debugging on the phone |
| two `device` lines | more than one device |
| one `device`, `install` prints `INSTALL_FAILED_UPDATE_INCOMPATIBLE` and fails | signed with another key |

- [ ] **Step 5: Stage** the script.

### Task 3: The release build itself, and the crash check

**Files:**
- Modify: `.claude/skills/android-crash-check/SKILL.md`
- Modify, only if Step 1 or 2 calls for it: the Android csproj
- Modify: `docs/specs/mediaplayer/2026-12-14-phone-release-build-design.md` (add "Built")

- [ ] **Step 1: Check JSON reflection.** In the Release output under `obj/Release/net11.0-android/`, read `System.Text.Json.JsonSerializer.IsReflectionEnabledByDefault` from the generated `runtimeconfig.json` (or the build's runtime properties). If it is `false`, set `JsonSerializerIsReflectionEnabledByDefault` to `true` in the Android csproj, publish again, and check it reads `true`.

- [ ] **Step 2: Read the Release build's trim and AOT warnings.** Report each one that names `Noxy.NET.*`, Fluxor or SignalR, with what it could break on the phone. Fix a certain break where it happens; otherwise list it for the hand check.

- [ ] **Step 3: Update the skill.** Under "What to read", item 1: on a release build `run-as` is refused; read items 2 to 5 first, then ask the user to install a debug build over it (`dotnet build <AndroidApp> -t:Install -f net11.0-android`, same key, `crash.log` is kept) and read the log. This is the one exception to "do not install".

- [ ] **Step 4: Run** the unit tests (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`). Expected: all pass.

- [ ] **Step 5: Add "Built"** to the spec (date, differences, what was not checked on the phone), and stage.

- [ ] **Step 6: Hand over to the user**, in this order. Until the app is uninstalled, do not deploy from the IDE once the real key exists: it may replace the app and wipe its data.
  1. Upload any song that exists only on the phone.
  2. `.\install-phone.ps1` — creates the key; it stops at the install because of the old signature.
  3. Back up `%USERPROFILE%\.noxy\android\`.
  4. Google Cloud Console: put the printed SHA-1 on the Android OAuth client (if it cannot be edited, make a new one and tell me its ID).
  5. Uninstall the app on the phone, then `.\install-phone.ps1` again.
  6. Check on the phone: everything under "Testing" in the spec.
