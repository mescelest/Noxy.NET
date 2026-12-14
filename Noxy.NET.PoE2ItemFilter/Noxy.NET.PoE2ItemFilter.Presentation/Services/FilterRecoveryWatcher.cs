using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

// Keeps the recovery copy up to date: when the open filter changes, it is written after a second of quiet. Nothing is written while a restore offer is pending, or the offered copy would be overwritten by the empty default filter.
public sealed class FilterRecoveryWatcher : IDisposable
{
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(1);

    private readonly IState<FilterState> _stateFilter;
    private readonly IState<FilterRecoveryState> _stateRecovery;
    private readonly RecoveryScheduler _scheduler;
    private object? _lastFilter;
    private bool _isUnwritten;

    public FilterRecoveryWatcher(IFilterStore store, IState<FilterState> stateFilter, IState<FilterRecoveryState> stateRecovery, TimeProvider timeProvider)
    {
        _stateFilter = stateFilter;
        _stateRecovery = stateRecovery;
        _scheduler = new(store.WriteRecovery, Delay, timeProvider);
        _lastFilter = stateFilter.Value.Filter;
    }

    public void Start()
    {
        _stateFilter.StateChanged += OnStateChanged;
        _stateRecovery.StateChanged += OnStateChanged;
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(_lastFilter, _stateFilter.Value.Filter))
        {
            _lastFilter = _stateFilter.Value.Filter;
            _isUnwritten = true;
        }

        // An edit made while the offer shows waits: it is written once the offer is gone, whether the user restored or discarded.
        if (!_isUnwritten || _stateRecovery.Value.Offer is not null) return;

        _isUnwritten = false;
        _scheduler.Notify(_stateFilter.Value.Filter);
    }

    public void Dispose()
    {
        _stateFilter.StateChanged -= OnStateChanged;
        _stateRecovery.StateChanged -= OnStateChanged;
        _scheduler.Dispose();
    }
}
