using Fluxor;
using Microsoft.AspNetCore.Components;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Presentation.Features.Run;
using Noxy.NET.Deploy.Presentation.Services;
using Noxy.NET.Shared.UI.Abstractions;

namespace Noxy.NET.Deploy.WindowsApp.Components.Targets;

// A page for one target: its status, the general actions beside the status, and the other actions, one card each.
public abstract class TargetPage : BaseComponentPageFluxor
{
    private TargetStatus? _status;
    private string? _shownKey;
    private int _latestRead;
    private int _readingCount;

    [Inject]
    protected DeployWorkspace Workspace { get; set; } = null!;

    [Inject]
    protected RunService Runner { get; set; } = null!;

    [Inject]
    protected IState<RunState> StateRun { get; set; } = null!;

    protected abstract DeployApp App { get; }
    protected abstract IDeployTarget Target { get; }

    protected bool IsBusy => StateRun.Value.IsRunning;
    protected IReadOnlyList<DeployAction> GeneralList => Target.Actions.Where(action => action.IsGeneral).ToList();
    protected IEnumerable<DeployAction> CardList => Target.Actions.Where(action => !action.IsGeneral);
    protected string Headline => _status?.Headline ?? AppTexts.StatusNotChecked;
    protected string? Detail => _status?.Detail;
    protected bool IsGood => _status?.IsGood ?? false;
    protected bool IsChecked => _status is not null;
    protected bool IsChecking => _readingCount > 0;

    // What the shown status is about: when it changes, the status is read again.
    protected virtual string StatusKey => App.Key;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        Workspace.Changed += WorkspaceChangedHandler;
    }

    protected override async ValueTask DisposeAsyncCore(bool disposing)
    {
        if (disposing) Workspace.Changed -= WorkspaceChangedHandler;

        await base.DisposeAsyncCore(disposing);
    }

    // The page stays when the address changes to another application, so this is asked every time.
    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        await CheckIfChanged();
    }

    private void WorkspaceChangedHandler() => InvokeAsync(CheckIfChanged);

    // Reads the status unasked, when what it is about is new and it can be had without asking the user anything.
    private async Task CheckIfChanged()
    {
        if (_shownKey == StatusKey) return;

        _shownKey = StatusKey;
        _status = null;
        DeployApp app = App;
        await Read(() => Workspace.ReadStatusQuietly(app, Target, CancellationToken.None));
    }

    protected async Task RunGeneralHandler(DeployAction action) => await RunHandler(action, new(new HashSet<string>()));

    protected virtual async Task RunHandler(DeployAction action, ActionInput input)
    {
        SaveFolder(action, input);
        await Runner.Start(action.Build(input), Workspace.CreateContext(_ => { }, App));
        await ReadStatus();
    }

    protected string? FolderOf(DeployAction action) => action.Folder is { } kind ? Workspace.Settings.FoldersFor(App).Of(kind) : null;

    // Asked for, or after a run: this may ask for a password.
    protected async Task ReadStatus()
    {
        DeployApp app = App;
        IDeployTarget target = Target;
        await Read(async () => await target.ReadStatus(Workspace.CreateContext(_ => { }, app), CancellationToken.None));
    }

    // Only the latest read counts: an older one may be about another application or other settings.
    private async Task Read(Func<Task<TargetStatus?>> read)
    {
        int number = ++_latestRead;
        _readingCount++;
        TargetStatus? status;
        try
        {
            status = await read();
        }
        catch (Exception e)
        {
            status = new(string.Format(AppTexts.StatusFailed, e.Message), false);
        }
        finally
        {
            _readingCount--;
        }

        if (number == _latestRead) _status = status;
        await InvokeAsync(StateHasChanged);
    }

    // The folder the user chose is kept for next time.
    private void SaveFolder(DeployAction action, ActionInput input)
    {
        if (action.Folder is not { } kind || input.Folder is not { } folder || folder == FolderOf(action)) return;

        Workspace.Save(Workspace.Settings.WithFolders(App, Workspace.Settings.FoldersFor(App).With(kind, folder)));
    }
}
