# Upgrade to .NET 11, with versions centralized

Date: 2026-12-12

## Intent

Stay current. The user has SDK 11.0.100 installed and wants the whole repo on .NET 11, and wants the next yearly upgrade to be a handful of line edits instead of a hand edit of every project file. The user's own reason: "stay current and up to date".

## Current state (verified 2026-12-12)

- About 28 projects: 23 `net10.0`, 1 `net10.0-android` (+1 `TargetFrameworks` in the Maui library), 4 `net10.0-windows10.0.19041.0`.
- No `Directory.Build.props`, `Directory.Packages.props`, `global.json` or `nuget.config` anywhere.
- Framework packages pinned at `10.0.15` per project (EF Core, ASP.NET Core, SignalR, Extensions, Data.Sqlite, System.IO.Hashing). `MauiVersion` (10.0.130) is declared in 18 places.
- Third-party: Fluxor 6.11.0, Mediator 3.0.2, TagLibSharp 2.3.0, SkiaSharp 4.158.0, Google.Apis.Auth 1.78.0, IdentityModel.JsonWebTokens 8.23.0, xunit.v3 4.0.3, Test.Sdk 18.12.0, coverlet 10.1.1.
- SDK 11.0.100 and runtime 11.0.0 are installed; `dotnet workload list` shows no workloads under SDK 11, so Android and Windows MAUI builds fail (NETSDK1147). Until now builds ran with SDK 10.0.404 via a scratch `global.json`.
- NuGet has stable 11.x for Microsoft.Maui.Controls (11.0.20), the MAUI Blazor WebView (11.0.20) and EF Core (11.0.1). Other packages are not yet checked.

## Goals

- Every project targets .NET 11 (`net11.0`, `net11.0-android`, `net11.0-windows10.0.19041.0`).
- Target framework and framework-package versions live in one place each.
- Unit tests pass, both MAUI apps build, the Android app installs and starts on the phone.
- The SDK 10 workaround is no longer needed.

## Non-goals

- Adopting new .NET 11 features or APIs.
- Refactoring unrelated code or fixing the existing NU1903 / CA1416 warnings (unless the upgrade changes them).
- Multi-targeting. No project keeps a `net10` target.

## Anti-goals

- A half-moved repo where some projects only build on SDK 10.
- Behaviour changes in the phone app that are not understood (battery in particular).
- A `global.json` in the repo (an earlier decision); the SDK is whatever `dotnet` resolves to.

## Constraints

- Never commit; new files are `git add`ed (user rule). Work happens in the working tree on `main` unless the user asks for a branch.
- Pre-production: no compatibility shims or fallbacks.
- Many uncommitted MediaPlayer changes (including a migration snapshot) already exist; the upgrade must not disturb them.
- The Windows app is often running and locks `bin/`; compile-check it into a scratch folder.

## Approaches considered

- **A. All at once, edit in place.** Fewest changes, but the next upgrade is another ~30-file hand edit.
- **B. All at once with centralized versions (chosen by the user).** Same move plus `Directory.Build.props` (target framework) and `Directory.Packages.props` (package versions). Costs one extra pass over every csproj and a change in how packages are declared.
- **C. Multi-target shared libraries and move app by app.** Doubles the build matrix and leaves two versions to keep current. Rejected: every app shares the same libraries.

## Design

1. **Workloads.** Install the MAUI Android and Windows workloads for SDK 11 (`dotnet workload install`; exact IDs per `dotnet workload search`). Global machine change, in scope.
2. **Target framework.** `Directory.Build.props` at the repo root sets the .NET major version once as a property. Library and API projects use `net$(Major).0`. The MAUI projects keep their platform suffix and derive it from the same property. Per-project
   `TargetFramework` lines are removed where the props file can supply them; where a project needs a platform suffix it keeps one line built from the property.
3. **Package versions.** `Directory.Packages.props` with central package management. Framework packages (EF Core, ASP.NET Core, Extensions, Data.Sqlite, System.IO.Hashing, SignalR) share one version property; MAUI packages share one `MauiVersion` property
   (replacing the 18 declarations). Third-party packages keep their own explicit versions, bumped only if they do not work on .NET 11.
4. **Order of work, verifying at each step:**
    1. Workloads, props files, convert csproj files to central management on `net10` first and confirm the build is unchanged.
    2. Flip the major version to 11, bump package versions.
    3. Libraries, API and unit tests: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest` (all ~3300 tests).
    4. EF Core 11: confirm `dotnet ef migrations has-pending-model-changes` (or equivalent) reports nothing new caused by the upgrade, separate from the user's own pending migration work.
    5. Windows apps: build into a scratch folder.
    6. Android app: Release build and install to the phone, as done today.
5. **Docs.** Update the stale `net10` mentions in `Noxy.NET.MusicTool/README.md` and `Noxy.NET.PoE2ItemFilter/README.md`, and the "SDK 11 trial" memory note once the move is done.

## Left to the builder

- Exact workload IDs and whether any third-party package needs a bump.
- Property names inside the props files.
- How to handle any project where central management conflicts with a package declaration.
- Fixing new compiler errors or analyzer warnings that .NET 11 introduces, minimally.

## Things to check by hand afterwards

- Phone app: plays audio, background playback, sync. The user's pending battery check should be compared against the pre-fix baseline knowing the runtime changed.
- Windows apps start and the web views render.

## Built (2026-12-12)

- `Directory.Build.props`: `DotNetMajor` (now `11`) with derived `NoxyTfm`, `NoxyAndroidTfm`, `NoxyWindowsTfm`. Every csproj uses these in `TargetFramework(s)`.
- `Directory.Packages.props`: central package management. `FrameworkPackageVersion` = 11.0.1 (all Microsoft framework packages), `MauiVersion` = 11.0.20, third-party versions unchanged (none needed a bump).
- Nine `PackageReference`s the SDK now flags as redundant (NU1510: DI.Abstractions, Hosting.Abstractions, Options) were removed; they ship with the .NET 11 framework.
- Verified: unit tests 4933/4933; integration tests 790 with 1-3 timing-dependent failures per run in the remote-playback and queue flow tests (varying tests; the same flakiness appears on net10: 1 failure in 2 of 3 runs); EF Core 11 reports no pending model
  changes in the three persistence projects (`dotnet-ef` global tool updated to 11.0.1); every Windows target compiles; a self-contained MusicTool publish works on SDK 11; the Android Release build installs on the phone (CPH2747).
- Machine setup the Android build needs on .NET 11: workload `maui-android`, JDK 21 or newer (`-p:JavaSdkDirectory=...`; `JAVA_HOME` still points at JDK 17), Android SDK platform 37.0 and build-tools 37.0.0 (installed with
  `-t:InstallAndroidDependencies -p:AcceptAndroidSDKLicenses=True`; stop the adb server first, it locks `platform-tools`).
- Not done: the new Blazor analyzer warning BL0016 (unguarded JS interop calls, 45 places) and CsWinRT1032 (one collection expression in the PoE2ItemFilter app) are new with .NET 11 and left alone; the known NU1903 package-vulnerability warnings remain for the
  transitive `Microsoft.Bcl.Cryptography` 10.0.2 and `Microsoft.Extensions.Validation` references in the Android/Maui projects.
- Follow-up (same day): the last NU1903 warning (transitive `Microsoft.Bcl.Cryptography` 10.0.2, pulled in by `Microsoft.IdentityModel.Tokens`) is fixed by `CentralPackageTransitivePinningEnabled` plus a `PackageVersion` of 11.0.1 in
  `Directory.Packages.props`. Turning pinning on exposed that `Google.Apis.Auth` needed 1.79.0, so that moved up from 1.78.0. The NU1903 deferral above no longer applies.
