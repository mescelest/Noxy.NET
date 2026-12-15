using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

// Keeps the library on disk: when it changes, a recovery copy is written after a second of quiet, and library.json after three, which also drops the copy.
// Nothing is written while the saved library is still being read, or while a restore offer is pending: the starter library, or the offered copy, would be written over.
public sealed class LibraryWatcher : IDisposable, ILibraryFlush
{
    private static readonly TimeSpan DelayRecovery = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan DelayLibrary = TimeSpan.FromSeconds(3);

    private readonly IState<LibraryState> _stateLibrary;
    private readonly IState<FilterRecoveryState> _stateRecovery;
    private readonly RecoveryScheduler _schedulerRecovery;
    private readonly RecoveryScheduler _schedulerLibrary;
    private Library? _lastLibrary;
    private bool _isUnwritten;

    public LibraryWatcher(IFilterStore filterStore, ILibraryStore libraryStore, IState<LibraryState> stateLibrary, IState<FilterRecoveryState> stateRecovery, TimeProvider timeProvider)
    {
        _stateLibrary = stateLibrary;
        _stateRecovery = stateRecovery;
        _schedulerRecovery = new(filterStore.WriteRecovery, DelayRecovery, timeProvider);
        _schedulerLibrary = new(async library =>
        {
            await libraryStore.Write(library);
            await filterStore.DeleteRecovery();
        }, DelayLibrary, timeProvider);
        _lastLibrary = stateLibrary.Value.Library;
    }

    public void Start()
    {
        _stateLibrary.StateChanged += OnStateChanged;
        _stateRecovery.StateChanged += OnStateChanged;
    }

    public async Task Flush()
    {
        await _schedulerRecovery.Flush();
        await _schedulerLibrary.Flush();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        LibraryState state = _stateLibrary.Value;

        if (!ReferenceEquals(_lastLibrary, state.Library))
        {
            _lastLibrary = state.Library;
            _isUnwritten = true;
        }

        // An edit made while the offer shows, or the library is read, waits: it is written once that is over.
        if (!_isUnwritten || state.IsLoading || _stateRecovery.Value.Offer is not null) return;

        _isUnwritten = false;
        _schedulerRecovery.Notify(state.Library);
        _schedulerLibrary.Notify(state.Library);
    }

    public void Dispose()
    {
        _stateLibrary.StateChanged -= OnStateChanged;
        _stateRecovery.StateChanged -= OnStateChanged;
        _schedulerRecovery.Dispose();
        _schedulerLibrary.Dispose();
    }
}
