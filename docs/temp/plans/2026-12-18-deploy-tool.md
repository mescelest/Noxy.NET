# Noxy Deploy Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A shared Windows app, "Noxy Deploy", that does what `Noxy.NET.MediaPlayer/deploy/{deploy,install-pc,install-phone}.ps1` do, through a left sidebar of targets, a main screen per target and a log along the bottom.

**Architecture:** `Noxy.NET.Deploy.Core` holds the steps and their ordering rules behind `IRemoteSession` (SSH) and `ILocalProcess` (child processes), so everything but the real SSH wire is unit-tested with fakes. `Noxy.NET.Deploy.Presentation` holds the Fluxor shell and run state and the run service. `Noxy.NET.Deploy.WindowsApp` is the MAUI Blazor shell, copied in pattern from Magpie.

**Tech Stack:** .NET 11, MAUI Blazor Hybrid (Windows), Fluxor, SSH.NET (NuGet id `SSH.NET`), xunit v3.

**Spec:** `docs/specs/shared/2026-12-18-deploy-tool-design.md`. The old scripts stay in `Noxy.NET.MediaPlayer/deploy/` as the reference to port from until Task 14; plan steps say "port from `<function>`" and mean that function in `deploy.ps1`, `install-pc.ps1` or `install-phone.ps1`.

## Global Constraints

- Never commit. New files are `git add`ed; no `rm` in repo commands (Edit/Write; name deletions first).
- Folder `Noxy.NET.Deploy/` at the repo root with `Noxy.NET.Deploy.Core`, `.Presentation`, `.WindowsApp`; namespaces `Noxy.NET.Deploy[.Core|.Presentation|.WindowsApp]`. Tests in `Noxy.NET.Test/Noxy.NET.Test.UnitTest/Shared/Deploy/`, fakes in `.../Shared/Deploy/Fakes/`. Added to `Noxy.NET.sln`.
- Settings in `%LOCALAPPDATA%\NoxyDeploy\settings.json`, never in the repo. The password is never stored, logged, put in an exception message or in the settings file; memory only, per session.
- Local tools stay child processes (`dotnet publish`, `dotnet ef`, `ISCC`, `adb`, `keytool`, `apksigner`); only SSH, upload and download are in-process. Arguments go in an argument list, never one concatenated string (the repo path is `D:\C# Projects\Noxy.NET`, with a space and a `#`).
- One run at a time, app-wide. The service is started again in a `finally` step, also after a failure or a cancel. Cancel is checked between steps and never inside the database step.
- Database order is fixed: service stopped; backup copy `<db>.bak-<yyyyMMdd-HHmmss>` on the server; download `<db>*`; `dotnet ef database update --project <Persistence> --startup-project <API> --connection "Data Source=<local db>"`; only if that succeeded upload the database and delete `<db>-wal` and `<db>-shm`; a missing remote database is logged and created by the migration.
- Runtime map: `aarch64`→`linux-arm64`, `armv7l`→`linux-arm`, `x86_64`→`linux-x64`. Refuse a server without `apt-get` or `systemctl`. Swap step ticked under 2000 MB RAM. Defaults: service `mediaplayer`, port 5000, `AppDir=/opt/<service>`, `DataDir=/var/lib/<service>`, `EnvFile=/etc/<service>.env`, adb `C:\Android\sdk\platform-tools\adb.exe`, key `~/.ssh/id_ed25519`, Android signing key in `%USERPROFILE%\.noxy\android`.
- Project rules: one class per file (related Fluxor state may share), logical classes with behaviour not helpers, `[EditorRequired]` never `required`, no inline logic in Razor markup, pages only compose components, lowercase kebab-case CSS classes, `::deep >` full chains (skill `blazor-scoped-css`), no size/colour/duration literals in CSS, ask before any new CSS variable, buttons set `Appearance`, user texts in `AppTexts.resx` + `AppTexts.Designer.cs` (resx LF, Designer CRLF), enums end in `Enum`, no `Async` suffix without a sync twin, `switch` lists every case, pre-production: no fallbacks.
- Tests run as executables: `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*Name"`. WindowsApp compile check: `dotnet build <csproj> -p:OutDir=<scratchpad>/appout/`. Razor and CSS cannot be run from the CLI: say plainly that the look is unchecked.

## Review Focus

- A wrong `sudo` password: the prompt comes again. Expect one clear error naming the password, the stored password dropped, no endless retry (Task 6).
- The service name from Settings contains a space, `;` or quote: expect refusal before any command is built; paths with spaces are quoted (Task 2).
- The link drops while the service is stopped, so the `finally` start fails: expect a failed run whose message says the service may still be stopped (Task 4).
- A step prints tens of thousands of lines or one huge line (`journalctl -f`, `dotnet publish`): expect a capped log that keeps the newest lines and an app that stays responsive (Task 7).
- Cancel pressed during the database step, or the app window closed mid-run: expect the database step to finish and the service to be started; closing asks first (Tasks 4, 7, 8).

## File map

- Core `Models/`: `LogLine`, `LogLevelEnum`, `StepStateEnum`, `RunResultEnum`, `ServerSettings`, `DeploySettings`, `ServerFacts`, `ActionOption`.
- Core `Services/`: `SecretMasker`, `ShellQuote`, `ServiceName`, `SettingsStore`, `HostKeyPolicy`, `DeployRun`, `PtyOutputParser`, `SshRemoteSession`, `LocalProcess`, `SetupScript`, `ServerProbe`.
- Core `Interfaces/`: `IRemoteSession`, `ILocalProcess`, `IPrompts`, `IDeployTarget`.
- Core `Steps/`: `DeployStep` and one class per step; `Plans/`: `DeployPlan`, `ServerUpdatePlan`, `ServerRestartPlan`, `ServerSetupPlan`, `PcInstallerPlan`, `PhoneInstallPlan`; `Targets/`: `ServerTarget`, `PcTarget`, `PhoneTarget`.
- Presentation: `Features/Shell/*`, `Features/Run/*`, `Services/RunService`, `Services/PromptService`.
- WindowsApp: `MauiProgram`, `Components/Layouts/*`, `Components/Log/*`, `Components/Targets/*`, `Components/Settings/*`, `Components/Dialogs/*`, `Pages/*`, `Resources/AppTexts.*`, `wwwroot/*`.

---

### Task 1: Projects, packages, solution

**Files:** Create `Noxy.NET.Deploy/Noxy.NET.Deploy.Core/Noxy.NET.Deploy.Core.csproj`, `Noxy.NET.Deploy/Noxy.NET.Deploy.Presentation/Noxy.NET.Deploy.Presentation.csproj`; Modify `Directory.Packages.props`, `Noxy.NET.sln`, `Noxy.NET.Test/Noxy.NET.Test.UnitTest/Noxy.NET.Test.UnitTest.csproj`; Create `Noxy.NET.Test/Noxy.NET.Test.UnitTest/Shared/Deploy/SmokeTest.cs` (removed in Task 2).

**Interfaces:** Produces the two buildable projects, `Noxy.NET.Deploy` as the root namespace, and the test references the later tasks use.

- [ ] **Step 1:** Create Core (`$(NoxyTfm)`, ImplicitUsings, Nullable, package `SSH.NET`) and Presentation (`$(NoxyTfm)`, package `Fluxor`, reference to Core); model both on `Noxy.NET.MusicTool.csproj` and `Noxy.NET.PoE2ItemFilter.Presentation.csproj`. Add `<PackageVersion Include="SSH.NET" ...>` to `Directory.Packages.props` with the latest stable version that restores on net11 (`dotnet package search SSH.NET`).
- [ ] **Step 2:** Add both projects to `Noxy.NET.sln` (`dotnet sln add`, with a solution folder `Deploy` if the sln groups its apps) and as `ProjectReference`s in the unit test csproj.
- [ ] **Step 3:** Write `SmokeTest.Builds` (a single `Assert.True(true)`, there only to prove the test project restores and builds with the new references); run `dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*SmokeTest"`. Expected: 1 passed, no restore errors.
- [ ] **Step 4:** `git add Noxy.NET.Deploy Noxy.NET.Test Directory.Packages.props Noxy.NET.sln`.

### Task 2: Log lines, secrets, quoting, service name

**Files:** Create in Core `Models/LogLine.cs`, `Models/LogLevelEnum.cs`, `Services/SecretMasker.cs`, `Services/ShellQuote.cs`, `Services/ServiceName.cs`; tests `SecretMaskerTest`, `ShellQuoteTest`, `ServiceNameTest`; delete `SmokeTest.cs` (name it first in the report).

**Interfaces:** Produces `record LogLine(string Text, LogLevelEnum Level)` with `LogLevelEnum { Info, Step, Warning, Error }`; `SecretMasker` (`void Add(string secret)`, `void Clear()`, `string Mask(string text)` replacing every occurrence with `••••`, ignoring empty secrets); `static ShellQuote.Of(string value) : string` (single-quoted for bash, an embedded `'` as `'\''`); `static ServiceName.Validate(string value) : string` (returns it, or throws `ArgumentException` unless it matches `^[a-z0-9][a-z0-9_.@-]*$`).

- [ ] **Step 1: Tests first.** `SecretMaskerTest.Mask_ReplacesEverySecretOccurrence`, `Mask_EmptySecretChangesNothing`, `Mask_SecretInsideLongerWord`. `ShellQuoteTest.Of_PathWithSpaces` (`/opt/my app` → `'/opt/my app'`), `Of_EmbeddedQuote` (`a'b` → `'a'\''b'`). `ServiceNameTest.Validate_AcceptsMediaplayer`, `Validate_RejectsSpaceSemicolonQuoteAndEmpty` (each throws `ArgumentException`).
- [ ] **Step 2:** Run each class. Expected: compile error or FAIL (types missing).
- [ ] **Step 3:** Implement the four types as specified; `SecretMasker` replaces longest secret first.
- [ ] **Step 4:** Run the three classes. Expected: all pass. `git add`.

### Task 3: Settings, server facts, host key policy

**Files:** Create in Core `Models/ServerSettings.cs`, `Models/DeploySettings.cs`, `Models/ServerFacts.cs`, `Services/SettingsStore.cs`, `Services/HostKeyPolicy.cs`; tests `ServerSettingsTest`, `ServerFactsTest`, `SettingsStoreTest`, `HostKeyPolicyTest`.

**Interfaces:** Produces:
- `record ServerSettings(string Address, string User, string Runtime, int MemoryMb, string Domain, string Service, int Port)` with `Target` (`user@address`), `AppDir`, `DataDir`, `EnvFile`, `RemoteDb` (`<DataDir>/Noxy.NET.MediaPlayer.sqlite`), `HasDomain`, `Default` (service `mediaplayer`, port 5000); `Service` is checked with `ServiceName.Validate` in the constructor body.
- `record DeploySettings(ServerSettings Server, string? HostKeySha256, string KeyFile, string RepoFolder, string AdbPath, string SdkPath, string IsccPath)` with `Default`.
- `ServerFacts.Parse(IEnumerable<string> lines) : ServerFacts` (input as printed by `ssh <t> 'echo ARCH=$(uname -m); echo APT=$(command -v apt-get); echo SYSTEMD=$(command -v systemctl); grep MemTotal /proc/meminfo'`), with `Runtime`, `MemoryMb`, `LowMemory` (< 2000); throws `UnsupportedServerException(message)` for no apt-get, no systemctl or an unknown architecture. Port the messages from `Read-Config`.
- `SettingsStore(string path)`: `DeploySettings Load()` (defaults when the file is missing), `void Save(DeploySettings)`.
- `HostKeyPolicy.Check(string? saved, string offered) : HostKeyDecisionEnum { AskUser, Trust, Reject }`: no saved → AskUser; equal → Trust; different → Reject.

- [ ] **Step 1: Tests first.** `ServerSettingsTest.Paths_FollowFromServiceName` (service `play` → `/opt/play`, `/var/lib/play`, `/etc/play.env`), `Service_WithSemicolon_Throws`. `ServerFactsTest.Parse_Pi` (aarch64, `MemTotal: 948000 kB` → `linux-arm64`, 925 MB, LowMemory true), `Parse_X64`, `Parse_NoApt_Throws`, `Parse_NoSystemd_Throws`, `Parse_UnknownArch_Throws`. `SettingsStoreTest.RoundTrip`, `Load_MissingFile_GivesDefaults`, `Save_NeverWritesAPassword` (the saved text has no property named like password). `HostKeyPolicyTest` three cases.
- [ ] **Step 2:** Run; Expected: FAIL/compile errors.
- [ ] **Step 3:** Implement. JSON with `System.Text.Json`, indented.
- [ ] **Step 4:** Run the four classes; Expected: pass. `git add`.

### Task 4: The run engine

**Files:** Create in Core `Steps/DeployStep.cs`, `Plans/DeployPlan.cs`, `Models/StepStateEnum.cs`, `Models/RunResultEnum.cs`, `Models/RunReport.cs`, `Interfaces/IRemoteSession.cs`, `Interfaces/ILocalProcess.cs`, `Steps/DeployContext.cs`, `Services/DeployRun.cs`, `Exceptions/DeployStepException.cs`; tests `DeployRunTest`; fakes `Fakes/FakeRemoteSession.cs`, `Fakes/FakeLocalProcess.cs` (both keep a `List<string> Calls` journal and take scripted exit codes per command prefix).

**Interfaces:** Produces:
- `IRemoteSession`: `Task<int> Run(string command, Action<LogLine> onLine, CancellationToken token)`; `Task UploadFolder(string localFolder, string remoteFolder, CancellationToken token)`; `Task UploadFile(string localFile, string remoteFile, CancellationToken token)`; `Task DownloadMatching(string remoteFolder, string namePrefix, string localFolder, CancellationToken token)`.
- `ILocalProcess`: `Task<int> Run(string file, IReadOnlyList<string> arguments, string? workingFolder, Action<LogLine> onLine, CancellationToken token)`.
- `abstract class DeployStep { string Name; virtual bool CanCancel => true; abstract Task Run(DeployContext context, CancellationToken token); }`. `DeployContext(IRemoteSession Remote, ILocalProcess Local, DeploySettings Settings, string Scratch, Action<LogLine> Log)`. A failing step throws `DeployStepException(message)`.
- `DeployPlan(string Name, IReadOnlyList<DeployStep> Steps, IReadOnlyList<DeployStep> Finally)`.
- `DeployRun.Run(DeployPlan plan, DeployContext context, Action<StepReport> onStep, CancellationToken token) : Task<RunReport>`; `StepReport(int Index, bool IsFinally, StepStateEnum State)` with `StepStateEnum { Waiting, Running, Done, Failed, Skipped }`; `RunReport(RunResultEnum Result, string? Message)` with `RunResultEnum { Succeeded, Failed, Cancelled }`.
- Rules: steps run in order; the token is checked between steps (→ Cancelled, remaining steps Skipped); a step with `CanCancel == false` is given `CancellationToken.None`; a `DeployStepException` or any other exception → Failed with its message passed through `SecretMasker`; Finally steps always run, with `CancellationToken.None`, even after failure or cancel; a Finally failure on a Failed/Cancelled run keeps the original result and appends `". The finally step '<name>' failed too: <message>."`; a Finally step failure on an otherwise good run → Failed; if any Finally step failed, the message also says `"the service may still be stopped"` when its name is the plan's start-service step (the plan marks it by passing `DeployStep.MayLeaveServiceStopped = true`).

- [ ] **Step 1: Tests first** (steps are small test-local subclasses recording into a list): `Run_RunsStepsInOrder`; `Run_StopsAtFirstFailure_AndSkipsTheRest`; `Run_FinallyRunsAfterFailure`; `Run_FinallyRunsAfterCancel`; `Run_CancelBetweenSteps_ReportsCancelled`; `Run_StepThatCannotCancel_GetsANonCancellableToken` (assert `token.CanBeCanceled == false` inside the step) and runs to its end when the run token is cancelled during it; `Run_FinallyFails_AfterFailure_KeepsFirstMessage`; `Run_FinallyFailsOnGoodRun_Fails` with message containing `the service may still be stopped`; `Run_MasksSecretsInMessage`.
- [ ] **Step 2:** Run `*DeployRunTest`; Expected: compile errors, then after stubs FAIL.
- [ ] **Step 3:** Implement as specified. `DeployContext.Log` is the only way steps write to the log.
- [ ] **Step 4:** Run; Expected: all pass. `git add`.

### Task 5: Server update and restart plans

**Files:** Create in Core `Steps/StopServiceStep.cs`, `StartServiceStep.cs`, `RestartServiceStep.cs`, `PublishAppStep.cs`, `UploadAppStep.cs`, `MakeExecutableStep.cs`, `DatabaseUpdateStep.cs`, `Plans/ServerUpdatePlan.cs`, `Plans/ServerRestartPlan.cs`; test `ServerUpdatePlanTest` (with the fakes).

**Interfaces:** Consumes Task 4. Produces `ServerUpdatePlan.Build(bool publish, bool migrate) : DeployPlan` (Steps `[Stop, Publish, Upload, MakeExecutable]` when publish, `[DatabaseUpdate]` when migrate, in the script's order: publish before migrate; Finally `[Start]` with `MayLeaveServiceStopped`); `ServerRestartPlan.Build() : DeployPlan`. Port from `Invoke-WithServiceStopped`, `Publish-App`, `Update-Database`, `Invoke-Restart`; "service exists" is the script's `Test-ServiceExists` check, run before Stop and Start so a not-yet-created service is skipped. `DatabaseUpdateStep.CanCancel == false` and does the whole fixed database order of Global Constraints inside one step; it logs the backup file's name. Remote paths go through `ShellQuote.Of`.

- [ ] **Step 1: Tests first**, against the journals: `Update_RunsTheScriptOrder` (journal: stop, `dotnet publish`, upload folder, `chmod +x`, backup `cp`, download, `dotnet ef`, upload file, `rm -f ...-wal ...-shm`, start); `Database_BackupComesBeforeDownload`; `Database_NoUploadWhenMigrationFails` (`dotnet ef` exit 1 → step throws; journal has no upload and no `rm -f`; Start still ran); `Database_MissingRemoteDb_SkipsBackupAndDownload_StillMigrates`; `Database_LogsTheBackupFileName` (matches `\.bak-\d{8}-\d{6}`); `Update_PublishOnly_HasNoDatabaseStep`; `Update_ServiceMissing_SkipsStopAndStart`; `Publish_UsesTheSettingsRuntime_AndArgumentList` (the repo folder with a space and `#` arrives as one argument); `Restart_RunsRestartAndIsActive`.
- [ ] **Step 2:** Run `*ServerUpdatePlanTest`; Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run; Expected: pass. `git add`.

### Task 6: The real SSH and process implementations

**Files:** Create in Core `Services/PtyOutputParser.cs`, `Services/SshRemoteSession.cs`, `Services/LocalProcess.cs`, `Interfaces/IPrompts.cs`, `Services/SudoPasswordSession.cs`; tests `PtyOutputParserTest`, `LocalProcessTest`, `SudoPasswordSessionTest`.

**Interfaces:** Consumes `IRemoteSession`, `ILocalProcess`, `HostKeyPolicy`, `SecretMasker`. Produces:
- `IPrompts`: `Task<string?> AskPassword(string reason, CancellationToken token)` (null = cancelled), `Task<bool> ConfirmHostKey(string fingerprintSha256)`.
- `PtyOutputParser(string sentinel)`: `Feed(string chunk) : IReadOnlyList<ParsedItem>` where an item is a line, a sudo prompt (a chunk ending with `[sudo] password for <user>:` or `Password:` without a newline) or the exit code from the sentinel line `<sentinel><code>`; strips ANSI escapes and `\r`; hides the echoed command and the sentinel line.
- `SudoPasswordSession(IPrompts prompts, SecretMasker masker)`: `Task<string?> PasswordFor(bool isRetry)`; the first call asks and remembers (and adds it to the masker); `isRetry` (the prompt came again) forgets the remembered password, clears it from the masker and throws `DeployStepException("The sudo password was not accepted.")`.
- `SshRemoteSession(ServerSettings, DeploySettings, SudoPasswordSession, IPrompts, SecretMasker)`: connects lazily with the key file when it exists and is accepted, else a password through `IPrompts.AskPassword`; its host key event uses `HostKeyPolicy` (AskUser → `ConfirmHostKey` and the caller saves the fingerprint through a `Func<string,Task> saveHostKey` constructor argument; Reject → throws an error naming the saved and offered fingerprints and saying the key changed). `Run` uses a pty shell stream, appends `; echo <sentinel>$?`, answers sudo prompts through `SudoPasswordSession`, and streams parsed lines to `onLine` masked. Transfers use SFTP, with quoted paths.
- `LocalProcess : ILocalProcess` (pattern: `Noxy.NET.MusicTool` `ProcessToolRunner`): `ArgumentList`, no shell, stdout and stderr streamed line by line (all `Info`; a failure comes from the exit code, which the step checks), cancellation kills the process tree, a missing file returns `-1` with an Error line.

- [ ] **Step 1: Tests first.** `PtyOutputParserTest`: `Feed_SplitsLinesAcrossChunks`, `Feed_StripsAnsiAndCarriageReturns`, `Feed_FindsExitCodeFromSentinel` (including a sentinel split across two chunks), `Feed_DetectsSudoPromptWithoutNewline`, `Feed_HidesTheEchoedCommand`. `SudoPasswordSessionTest`: `FirstCall_AsksOnce_AndRemembers`, `Retry_ForgetsMasksOffAndThrows` (masker no longer holds it), `Cancelled_Prompt_Throws`. `LocalProcessTest` (real, `cmd.exe /c echo a`, a path argument with a space and `#` echoed back whole, a non-zero exit code, a missing file gives `-1`, cancel returns promptly for `cmd.exe /c ping -n 30 127.0.0.1`).
- [ ] **Step 2:** Run the three classes; Expected: FAIL.
- [ ] **Step 3:** Implement. `SshRemoteSession` has no unit test; it is checked by hand in Task 10.
- [ ] **Step 4:** Run; Expected: pass; build Core with 0 warnings. `git add`.

### Task 7: Presentation state and the run service

**Files:** Create in Presentation `Features/Shell/DeployShellState.cs` (+ actions and reducers in the same file group, as in `FilterShellState.cs`), `Features/Run/RunState.cs` (+ actions, reducers), `Services/RunService.cs`, `Services/PromptService.cs`; tests `DeployShellReducerTest`, `RunReducerTest`, `RunServiceTest`.

**Interfaces:** Consumes `DeployRun`, `IPrompts`. Produces:
- `DeployShellState { Layout (Wide/Narrow via DeployShellLayoutEnum), LeftOpen, LogOpen, LogHeight }` with `IsLeftOverlay`, `IsScrimShown`; actions `ShellLayoutChangedAction`, `ShellLeftToggledAction`, `ShellLogToggledAction`, `ShellLogResizedAction`.
- `RunState { bool IsRunning, string PlanName, IReadOnlyList<StepView> Steps (Name, State, IsFinally), IReadOnlyList<LogLine> Lines, RunResultEnum? Result, string? Message }`; actions `RunStartedAction(string PlanName, IReadOnlyList<string> StepNames, IReadOnlyList<string> FinallyNames)`, `RunStepChangedAction(StepReport)`, `RunLineAddedAction(LogLine)`, `RunFinishedAction(RunReport)`, `RunClearedAction`. The line list keeps at most `RunState.MaxLines = 5000` newest lines, and a line is cut to 2000 characters with `…`.
- `RunService(IDispatcher, IState<RunState>)`: `Task<bool> Start(DeployPlan, DeployContext)` (returns false and does nothing while `IsRunning`), `Cancel()`, opens the log (`ShellLogToggledAction` only if closed) when a run starts.
- `PromptService : IPrompts`: queues a password or host key request as state the dialogs bind to (`PromptState`), completes a `TaskCompletionSource` when the dialog answers.

- [ ] **Step 1: Tests first.** `DeployShellReducerTest`: layout change, left toggle only matters when overlay, scrim shown only for an open overlay sidebar, log open on `ShellLogToggledAction`. `RunReducerTest`: start fills steps as Waiting, step change updates one step, lines cap at 5000 keeping the newest, a 5000-char line is cut, finish sets Result, clear empties. `RunServiceTest`: second `Start` while running returns false and runs nothing; `Start` opens the log; `Cancel` cancels the token the plan sees; a finished run leaves `IsRunning == false`.
- [ ] **Step 2:** Run; Expected: FAIL.
- [ ] **Step 3:** Implement; reducers are pure static methods, as in the other apps' Fluxor features.
- [ ] **Step 4:** Run; Expected: pass. `git add`.

### Task 8: The Windows app shell

**Files:** Create `Noxy.NET.Deploy/Noxy.NET.Deploy.WindowsApp/` modelled file by file on `Noxy.NET.PoE2ItemFilter.WindowsApp` and `Noxy.NET.MusicTool.WindowsApp`: csproj (`AssemblyName` `NoxyDeploy`, `ApplicationTitle` Noxy Deploy, new `ApplicationId` `com.noxy.net.deploy`, references to Shared, Shared.UI, Shared.UI.Fluxor, Shared.Windows, Core, Presentation, packages as in Magpie), `App.xaml(.cs)`, `MainPage.xaml(.cs)`, `MauiProgram.cs` (Fluxor scan of WindowsApp and Presentation assemblies; singletons `SettingsStore` at `%LOCALAPPDATA%\NoxyDeploy\settings.json`, `SecretMasker`, `PromptService` as `IPrompts`, `RunService`, `LocalProcess`), `AppConstants.cs` (`WindowMinimumWidth` 880), `Platforms/Windows/*`, `Properties/launchSettings.json`, `_Imports.razor`, `wwwroot/index.html`, `wwwroot/css/{app,variables,breakpoints}.css`, `wwwroot/fonts/MaterialSymbolsOutlined.woff2`, `Resources/AppTexts.resx` + `.Designer.cs` (texts for the shell), icon and splash images, `.gitignore`; `Components/Layouts/{AppLayout,BreakpointWatcher,DeploySidebar,SidebarToggleButtons}.razor`, `Components/Log/{LogPanel,LogLineView}.razor` (+ `.razor.css`), `Pages/{Server,Pc,Phone,Settings}.razor` as empty placeholders that compose one empty component each; test `Shared/Deploy/StyleRuleTest.cs` (copy the shape of `PoE2ItemFilter/StyleRuleTest.cs`, pointed at the Deploy WindowsApp).

**Interfaces:** Consumes Task 7 states. Produces the routes `/server`, `/pc`, `/phone`, `/settings` (`/` redirects to `/server`) and the layout: left sidebar (links Server, PC app, Phone app, a divider, Settings; slides over on `--layout-narrow` with a toggle and scrim as in Magpie), main area, collapsible log panel along the bottom (header with a collapse button and Clear, body renders `RunState.Lines` by level colour using existing colour tokens). Closing the window while `IsRunning` asks first (the window-close hook in `Platforms/Windows`; on yes it cancels and waits for the finally steps).

- [ ] **Step 1:** Build the scaffold. Read `docs/UI-GUIDE.md` and the Magpie `AppLayout.razor.css` before writing CSS; use the `blazor-scoped-css` skill; no new CSS variables without asking the user.
- [ ] **Step 2:** `dotnet build Noxy.NET.Deploy/Noxy.NET.Deploy.WindowsApp/Noxy.NET.Deploy.WindowsApp.csproj -p:OutDir=<scratchpad>/appout/`. Expected: 0 errors, no RZ10012.
- [ ] **Step 3:** Run `*StyleRuleTest` of Deploy; Expected: pass. Read the compiled `.razor.rz.scp.css` of `AppLayout` and `LogPanel` to confirm the `::deep` chains start at your own elements.
- [ ] **Step 4:** `git add`. Report that the look is unchecked and list what to look at (sidebar, log collapse, narrow window).

### Task 9: Settings page, dialogs, server detection, key login

**Files:** Create in Core `Services/ServerProbe.cs`, `Steps/InstallSshKeyStep.cs`, `Plans/SshKeyPlan.cs`; in WindowsApp `Components/Settings/{ServerSettingsSection,HostKeySection,AuthenticationSection,LocalToolsSection}.razor`, `Components/Dialogs/{PasswordDialog,HostKeyDialog,ConfirmRunDialog}.razor` (+ css), texts; Modify `Pages/Settings.razor`; tests `ServerProbeTest`, `SshKeyPlanTest`.

**Interfaces:** Consumes Tasks 3, 6, 7. Produces `ServerProbe.Detect(IRemoteSession, ServerSettings, Action<LogLine>, CancellationToken) : Task<ServerFacts>` (runs the facts command from Task 3, parses it), `SshKeyPlan.Build() : DeployPlan` (port from `Install-SshKey`: creates `~/.ssh/id_ed25519` when missing, appends the public key to the server's `authorized_keys` once). The Settings page has the four sections of the spec (Server with a Detect button that fills Runtime and MemoryMb and shows the refusal text; Host key with the fingerprint and Forget; Authentication with the key file and "Set up key login"; Local tools with found/not found marks for adb, SDK, ISCC and the repository folder, found by walking up from the app folder to the one holding `Noxy.NET.sln`). `PasswordDialog` and `HostKeyDialog` bind to `PromptState`; `ConfirmRunDialog` takes `Title`, `StepNames` (EditorRequired), says the service will be down, and for set-up asks the administrator email.

- [ ] **Step 1: Tests first.** `ServerProbeTest.Detect_ParsesAndSends_TheFactsCommand` (journal contains the command, result `Runtime == "linux-arm64"`), `Detect_NoApt_Throws`. `SshKeyPlanTest.KeyExists_DoesNotRegenerate`, `KeyMissing_Generates_ThenInstalls` (journal order), `AlreadyInstalled_DoesNotAppendTwice`.
- [ ] **Step 2:** Run; Expected: FAIL. **Step 3:** Implement Core, then the UI. **Step 4:** Run Core tests; Expected: pass; WindowsApp build and `StyleRuleTest` as in Task 8. `git add`.

### Task 10: The server page (end of phase 1)

**Files:** Create in Core `Interfaces/IDeployTarget.cs`, `Models/ActionOption.cs`, `Models/DeployAction.cs`, `Targets/ServerTarget.cs`; in WindowsApp `Components/Targets/{TargetHeader,ActionBar,OptionChecklist,RunChecklist,ServerPanel}.razor` (+ css), `Components/Log/LiveLogStream.razor` if needed; Modify `Pages/Server.razor`; tests `ServerTargetTest`.

**Interfaces:** Produces `IDeployTarget { string Name; IReadOnlyList<DeployAction> Actions; Task<TargetStatus> ReadStatus(DeployContext, CancellationToken) }`, `DeployAction(string Name, string Icon, IReadOnlyList<ActionOption> Options, bool TakesServiceDown, Func<IReadOnlySet<string>, DeployPlan> Build)`, `ActionOption(string Key, string Name, bool Selected)`, `TargetStatus(string Headline, bool IsGood, string? Detail)`. `ServerTarget` (settings in) offers Update (options `publish` and `migrate`, both ticked), Restart, Logs (a plan with one streaming step `journalctl -u <service> -f` that ends when cancelled and reports Cancelled as a normal stop) and, from Task 11, Set up. Status: `systemctl is-active <service>` plus the domain. `ServerPanel` composes the header (status, address, domain), the action buttons (Outline appearance, disabled while `IsRunning`), the option checklist, `RunChecklist` (ticking steps, current step, Cancel), and `ConfirmRunDialog` before a plan with `TakesServiceDown`.

- [ ] **Step 1: Tests first.** `ServerTargetTest.Update_BuildsPlanFromTheTickedOptions` (neither ticked → refuses with a message), `Restart_HasNoOptions`, `Logs_PlanEndsAsStoppedNotFailed`, `Status_Active_IsGood`, `Status_Inactive_IsNotGood`.
- [ ] **Step 2:** Run; Expected: FAIL. **Step 3:** Implement. **Step 4:** Run Core tests; WindowsApp build; `StyleRuleTest`. `git add`.
- [ ] **Step 5 (the owner, by hand, on the Pi):** list for the owner: Detect server; accept the host key; Update with both options; Restart; Logs and Stop; Cancel during publish (service comes back); wrong sudo password (clear error). Record in the spec's "Built" section what was and was not run.

### Task 11: Set up a new server (phase 2)

**Files:** Create in Core `Services/SetupScript.cs`, `Steps/RunSetupScriptStep.cs`, `Plans/ServerSetupPlan.cs`; Modify `Targets/ServerTarget.cs`, `Components/Targets/ServerPanel.razor`, texts; tests `SetupScriptTest`, `ServerSetupPlanTest`.

**Interfaces:** Produces `SetupScript.Build(ServerSettings, IReadOnlySet<string> parts, string adminEmail, string jwtSecretHex, string setupKeyHex) : string` with parts `packages`, `swap`, `service`, `https` (port the `$Bash*` here-strings and the `__PLACEHOLDER__` replacement from `deploy.ps1`; output uses `\n` only, starts with `set -e`; `https` and Caddy install only when the settings have a domain); `ServerSetupPlan.Build(parts, deploy)` runs the script step (uploads `setup.sh` to `/tmp/mediaplayer-setup.sh`, runs it, removes it, as `Invoke-ServerScript`) and, when `deploy`, the Update steps of Task 5, with Stop before and Start in Finally exactly as `Invoke-Setup`. The administrator email is asked only when the env file is missing on the server. The page ends a run that included `https` with the "still to do by hand" notes of `Invoke-Setup`.

- [ ] **Step 1: Tests first.** `SetupScriptTest`: one test per part combination of interest (`packages` without domain has no Caddy; with domain has it; `swap` sets `CONF_SWAPSIZE=1024`; `service` keeps an existing secrets file, asserted by the script's `test -f`/`if` guard text; no `\r`; the admin email and a quoted service name appear; none of the `__X__` placeholders remain). `ServerSetupPlanTest.SetupWithDeploy_HasStopFirstAndStartFinally`, `SetupWithoutDeploy_StartIsNotFinally`, `EmailAskedOnlyWhenEnvMissing`.
- [ ] **Step 2:** Run; Expected: FAIL. **Step 3:** Implement. **Step 4:** Run; WindowsApp build. `git add`.

### Task 12: PC app target (phase 3)

**Files:** Create in Core `Steps/{PublishPcAppStep,MakeInstallerStep,RunInstallerStep}.cs`, `Plans/PcInstallerPlan.cs`, `Services/IsccFinder.cs`, `Targets/PcTarget.cs`; in WindowsApp `Components/Targets/PcPanel.razor`; Modify `Pages/Pc.razor`; tests `PcInstallerPlanTest`, `IsccFinderTest`.

**Interfaces:** Produces `PcInstallerPlan.Build(bool install) : DeployPlan` porting `install-pc.ps1` (read the target framework and version with `dotnet msbuild <project> -getProperty:NoxyWindowsTfm` and `ApplicationDisplayVersion`, clear the scratch and output folders, `dotnet publish -c Release -f <tfm> --self-contained true -o <scratch>`, check `NoxyPlayer.exe` exists, `ISCC /DSourceFolder=… /DAppVersion=… /DOutputFolder=… installer/NoxyPlayer.iss`, check `NoxyPlayer-Setup.exe`, start it when `install`). `IsccFinder.Find(DeploySettings, Func<string,bool> exists, string? onPath) : string?` (setting, PATH, then the three Inno Setup 6 folders); the missing-tool error carries the `winget install JRSoftware.InnoSetup` hint. Status: ISCC found and SDK present.

- [ ] **Step 1: Tests first.** `PcInstallerPlanTest.Build_RunsThePublishThenIscc` (journal order; arguments are lists; scratch cleared first), `Build_MissingExe_Fails`, `Build_MissingSetup_Fails`, `Install_StartsTheSetup_BuildOnlyDoesNot`. `IsccFinderTest` for each lookup order case and not found.
- [ ] **Step 2:** Run; Expected: FAIL. **Step 3:** Implement. **Step 4:** Run; WindowsApp build; `StyleRuleTest`. `git add`.

### Task 13: Phone app target (phase 3)

**Files:** Create in Core `Steps/{CreateSigningKeyStep,PublishPhoneAppStep,VerifyApkStep,AdbInstallStep}.cs`, `Plans/PhoneInstallPlan.cs`, `Targets/PhoneTarget.cs`; in WindowsApp `Components/Targets/PhonePanel.razor`; Modify `Pages/Phone.razor`; tests `PhoneInstallPlanTest`.

**Interfaces:** Produces `PhoneInstallPlan.Build(bool install) : DeployPlan` porting `install-phone.ps1`: create the keystore and password file in the key folder on the first run (trailing backslash trimmed; the page shows the "back that folder up, do not run from the IDE until the phone's app is signed with it" notice after creation), read `NoxyAndroidTfm`, `dotnet publish -c Release -f <tfm> -p:NoxyKeyFolder=<folder> -o <scratch>`, `apksigner verify --print-certs`, log the SHA-1, and when `install` run `adb devices` (stop with the script's message when no device or adb is missing), `adb install -r <apk>` and require `Success` in its output. Status: the devices `adb devices` lists.

- [ ] **Step 1: Tests first.** `Build_FirstRun_CreatesKeyBeforePublish`, `Build_KeyExists_DoesNotRecreate`, `Build_NoDevice_StopsBeforeInstall` (build still happened), `Build_AdbOutputWithoutSuccess_Fails`, `BuildOnly_NeverCallsAdb`, `Build_KeyFolderTrailingBackslashIsTrimmed`.
- [ ] **Step 2:** Run; Expected: FAIL. **Step 3:** Implement. **Step 4:** Run the whole unit suite (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest`) and read the result; name any failure that is not Deploy's (a known one: `ParameterRuleTest.NoOptionalParameter_IsANonNullableValueType` on `Playlist.razor`). WindowsApp build. `git add`.
- [ ] **Step 5 (the owner, by hand):** PC "Build and install" and the phone "Build and install" with a phone attached; record the result in the spec's "Built" section.

### Task 14: Retire the scripts (only when the owner says so)

Do this task only after the owner reports the app has done a real update, a restart, a log view, a PC build and a phone build on their machine. Do not start it on its own.

- [ ] **Step 1:** Name the files to remove to the owner: `Noxy.NET.MediaPlayer/deploy/deploy.ps1`, `install-pc.ps1`, `install-phone.ps1`, and `deploy.config.json` if present (it is the owner's data: ask before removing it). Keep `installer/NoxyPlayer.iss`; the PC plan points at it by its current path.
- [ ] **Step 2:** Remove them with the owner's yes; grep the repo for the script names (docs, READMEs) and update those mentions.
- [ ] **Step 3:** Append a "Built" section to `docs/specs/shared/2026-12-18-deploy-tool-design.md`: what exists, what was verified (test counts, builds), what was verified by hand, what was not run. Delete this plan and its ledger (`docs/temp/ledger-deploy-tool.md` if it exists) with the owner's yes. `git add`.
