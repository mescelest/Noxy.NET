using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

// Says at once when the library did not reach the server, or has to be chosen between, wherever the user is in the app.
public sealed class SyncReportWatcher(ILibrarySync sync, IDispatcher dispatcher, IToastService toasts) : IDisposable
{
    private Guid? _toastID;
    private string? _problem;

    public void Start()
    {
        sync.Reported += OnReported;
        sync.ConflictsFound += OnConflictsFound;
    }

    public void Dispose()
    {
        sync.Reported -= OnReported;
        sync.ConflictsFound -= OnConflictsFound;
    }

    // The same problem is said once, not at every try.
    private void OnReported(string? problem)
    {
        if (problem != _problem)
        {
            _problem = problem;
            if (_toastID is { } id) toasts.Dismiss(id);
            _toastID = problem is null ? null : toasts.ShowError(problem).ID;
        }

        dispatcher.Dispatch(new SyncReportedAction(problem));
    }

    private void OnConflictsFound(IReadOnlyList<MergeConflict> conflictList) => dispatcher.Dispatch(new SyncConflictsFoundAction(conflictList));
}
