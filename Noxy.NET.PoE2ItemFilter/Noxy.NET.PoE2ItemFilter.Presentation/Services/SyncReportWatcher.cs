using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

// Says at once when the library did not reach the server, wherever the user is in the app.
public sealed class SyncReportWatcher(ILibrarySync sync, IDispatcher dispatcher, IToastService toasts) : IDisposable
{
    private Guid? _toastID;

    public void Start()
    {
        sync.Reported += OnReported;
    }

    public void Dispose()
    {
        sync.Reported -= OnReported;
    }

    private void OnReported(string? problem)
    {
        if (_toastID is { } id) toasts.Dismiss(id);
        _toastID = problem is null ? null : toasts.ShowError(problem).ID;

        dispatcher.Dispatch(new SyncReportedAction(problem));
    }
}
