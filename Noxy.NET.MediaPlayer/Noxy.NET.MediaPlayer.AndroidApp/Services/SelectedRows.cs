namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The rows ticked in a list's select mode. The list ticks them; the trash button in the header, which is not part of the list, asks for them to be removed.
public class SelectedRows
{
    private readonly HashSet<Guid> _set = [];
    private Func<List<Guid>, Task>? _remove;

    public event Action? Changed;

    public int Count => _set.Count;

    public bool Contains(Guid id) => _set.Contains(id);

    // The list on screen says how its rows are removed.
    public void Attach(Func<List<Guid>, Task> remove)
    {
        _remove = remove;
        Clear();
    }

    // A list that is left after the next one has attached itself takes nothing away.
    public void Detach(Func<List<Guid>, Task> remove)
    {
        if (_remove != remove) return;

        _remove = null;
        Clear();
    }

    public void Toggle(Guid id)
    {
        if (!_set.Remove(id)) _set.Add(id);

        Changed?.Invoke();
    }

    // Ticks all of the rows at once, so the lists and buttons that follow the selection draw once, not once for each row.
    public void AddRange(IEnumerable<Guid> idList)
    {
        int before = _set.Count;
        _set.UnionWith(idList);
        if (_set.Count != before) Changed?.Invoke();
    }

    // Forgets the rows that are no longer there.
    public void Keep(IEnumerable<Guid> idList)
    {
        int before = _set.Count;
        _set.IntersectWith(idList);
        if (_set.Count != before) Changed?.Invoke();
    }

    public void Clear()
    {
        if (_set.Count == 0) return;

        _set.Clear();
        Changed?.Invoke();
    }

    public async Task Remove()
    {
        if (_remove is null || _set.Count == 0) return;

        List<Guid> idList = [.. _set];
        Clear();
        await _remove(idList);
    }
}
