---
name: android-crash-check
description: Use when the user says the Android media player app crashed, stopped, or died on their phone, or asks to check the crash logs on the phone. Pulls the app's own crash.log and Android's crash records over adb and works out what ended the app.
---

# Checking the phone for a crash of the media player app

The app is `com.noxy.net.mediaplayer`. `adb` is at `C:/Android/sdk/platform-tools/adb.exe` (not on PATH). Use it from the Bash tool: `ADB="C:/Android/sdk/platform-tools/adb.exe"`.

## Before anything

- Do not start, install or restart the app: a restart pushes the evidence out of the logs. Only read.
- `$ADB devices` first. No device listed: say so and ask the user to connect the phone (USB debugging on). Do not go on without it.
- Tell the user the time on the phone (`$ADB shell date`), since the crash is matched to it. Ask when the crash was only if the records below do not make it clear.

## What to read

Run these, newest first, and compare the timestamps with when the user says it happened:

1. **The app's own log** (managed exceptions, written by `Services/CrashLog.cs`; works on a debug build):
   `$ADB shell run-as com.noxy.net.mediaplayer cat files/crash.log`
   Each entry has the time, the source (`AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, `AndroidEnvironment.UnhandledExceptionRaiser`), the thread and the full stack. If `run-as` is refused, the phone has a release build: see below.

**Release build** (installed by `Noxy.NET.MediaPlayer/deploy/install-phone.ps1`): read items 2 to 5 first. Then ask the user to let a debug build be installed over it, the one exception to "do not install". It is signed with the same key from
`%USERPROFILE%\.noxy\android`, so `crash.log` is kept:
`dotnet build Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp -f net11.0-android -p:EmbedAssembliesIntoApk=true`
`$ADB install -r Noxy.NET.MediaPlayer/Noxy.NET.MediaPlayer.AndroidApp/bin/Debug/net11.0-android/com.noxy.net.mediaplayer-Signed.apk`
**Never** use `-t:Install` or an IDE deploy for this: when the signature differs, they uninstall the app and its data without asking. `adb install -r` refuses instead; then stop, and never uninstall.
2. **How the app's last processes ended**:
   `$ADB shell "dumpsys activity exit-info com.noxy.net.mediaplayer"`
   Read `timestamp`, `reason` and `description`. `PACKAGE UPDATED` and `FORCE STOP` are the user's own deploys, not crashes. `CRASH`, `CRASH_NATIVE`, `ANR`, `LOW MEMORY`, `OTHER KILLS BY SYSTEM` and `EXIT_SELF` with a status other than 0 are the ones that
   matter.
3. **Native crashes**: `$ADB logcat -b crash -d | tail -80`, and `$ADB shell "dumpsys dropbox --print data_app_native_crash"`.
4. **Managed or Java crashes the app did not log**: `$ADB shell "dumpsys dropbox --print data_app_crash"`, and `$ADB logcat -d -b all | grep -E "FATAL EXCEPTION|AndroidRuntime|Unhandled managed"`.
5. **The service and notification around the time**: `$ADB logcat -d -b events | grep -E "am_foreground_service|am_stop_idle|am_proc_died|am_kill|notification_(enqueue|cancel)" | grep -E "noxy|10131"`.

## Known noise

Native `SIGBUS` in `libmonosgen-2.0.so` (`mono_assembly_*`, `mono_string_new_checked`) with a process uptime of 1-2 seconds, right after a `PACKAGE UPDATED` kill, is a redeploy artifact, not a crash in the app's code. Do not report it as the user's crash
unless it is the only thing at that time.

## Report

Say plainly: which record matches the time the user gave, the exception or signal, and the top frames in the app's own code (`Noxy.NET.*`). If nothing matches, say that nothing was recorded and which of the five sources were empty. Do not guess a cause from
absence of evidence.

Then find the code in the stack, and follow the systematic-debugging skill: no fix until the cause is understood. Earlier hypotheses, not confirmed: `PlaybackService` Remove/Start racing at a song change (`ForegroundServiceDidNotStartInTimeException`), and
exceptions in event subscribers on timer threads (`AudioPlayer.Changed`, `FadeStep`).
