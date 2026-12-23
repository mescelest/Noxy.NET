# Phone app: release build

## Intent

Put a release build of NoxyPlayer on the user's own Android phone, sideloaded, in place of the debug build. The current version works and the server is up to date.

## Goals

- One command on this PC builds a signed release APK and installs it on the connected phone.
- Every build of the phone app, debug or release, is signed with the same key, so one installs over the other and keeps the app's data.
- Google sign-in works with one Android OAuth client.
- Everything that works in the debug build works in the release build.

## Non-goals

Play Store (listing, app bundle, version numbering), sharing the APK with others, update checks in the app.

## Anti-goals

- The key or its password ends up in the repository.
- The build stops working on a machine without the key.

## Approaches

1. **New release key (chosen).** The user's own key, to back up and reuse. Costs one uninstall (sign in and download again) and a new fingerprint in Google Cloud Console.
2. **Keep the debug key.** Nothing to reinstall or register, but the app stays tied to a key the Android tools generated on this PC, with a publicly known password.

## Design

- **Key:** `%USERPROFILE%\.noxy\android\`, holding the keystore and a password file. The script creates both on its first run, with a random password, and prints the SHA-1 fingerprint. The user backs the folder up.
- **Signing:** the app project signs every configuration with that key when it is there, and falls back to the default debug key when it is not.
- **Script:** `Noxy.NET.MediaPlayer/deploy/install-phone.ps1` creates the key if needed, builds the release APK and runs `adb install -r` (`C:\Android\sdk\platform-tools\adb.exe`). If the phone holds a build signed with another key, it says so and stops. It
  never uninstalls.
- **Release settings:** the .NET defaults for trimming and compiling. A failure that only shows in release is fixed where it happens.
- **Crash logs:** a release app is not debuggable, so `crash.log` cannot be pulled from it. Installing a debug build over it gives access again and keeps the file. The `android-crash-check` skill says this.

## The user's steps, once

1. Upload any song that exists only on the phone.
2. Run `install-phone.ps1 -BuildOnly`: it creates the key and prints its SHA-1.
3. Back up `%USERPROFILE%\.noxy\android\`.
4. In Google Cloud Console, replace the SHA-1 on the Android OAuth client (`com.noxy.net.mediaplayer`) with the new one. If it cannot be edited, create a new client; its ID goes into `AppConstants.AndroidClientId` and the server's `Google:ClientIdList`.
5. Uninstall the app from the phone, then run the script.

**Do not run the app from the IDE between steps 2 and 5, or from a PC without the key afterwards.** When the signature differs, the IDE's deploy (and `-t:Install`) uninstalls the app and its data without asking.

## Testing

By hand on the phone, with the release build: sign in; library, search, queue and playlists; upload and download; playback with the screen off, notification and headset buttons; playlist picture; remote control in both directions; settings; admin pages;
restart the app and find it still signed in.

## Left to the builder

Property layout in the project file, and the script's messages.

## Built

The scripts named in this document were removed on 2026-12-23. Noxy Deploy (`docs/specs/shared/2026-12-18-deploy-tool-design.md`) does the phone build and install now.

Built as designed, on 2026-12-14. Where it differs, or says more:

- `install-phone.ps1` also takes `-KeyFolder`, `-BuildOnly` and `-Adb`. It stops before the build when there is no single phone ready, or when only half of the key is there.
- `.gitignore` ignores `*.ps1`, so the script, like `deploy.ps1`, is not in the repository.
- The password file holds the password on two lines: the Android signer reads one for the store and one for the key.
- Release trims in `partial` mode. The app's libraries, Fluxor and TagLib are not trimmed; JSON reflection stays on. SignalR's client is trimmed.
- A review found two ways the script could install the wrong APK (a key folder ending in a backslash; an APK left by an earlier run). Both are fixed. The IDE only signs with a key in the default folder, not one given with `-KeyFolder`.
- .NET Android does not sign again when only the key changes, so the first install put an APK signed with a test key on the phone. The project now makes the key an input of the signing step, and the script reads the APK's certificate (`-Sdk` for another SDK
  folder) and installs only one signed with the user's key.
- Not checked: anything on the phone. The script was checked with a throwaway key and a stand-in for `adb`.

**Minor issues left in the script.** A first run under PowerShell 5.1 with redirected output can fail on keytool's progress line; a first run stopped midway leaves only the password file, reported as a lost backup; an empty SHA-1 and a missing JDK are reported
poorly. Release builds show framework exception messages as resource keys in `crash.log`.
