using System.Text.Json;

namespace Noxy.NET.Accounts.Presentation.Services;

/// <summary>The tabs, which are there again at the next start.</summary>
public class TabService
{
    private const string StoreKey = "tabs";

    private readonly HttpClient _client;
    private readonly ServerResolver _resolver;
    private readonly TabSessionFactory _sessions;
    private readonly IKeyValueStore _store;
    private readonly List<AdminTab> _tabs = [];
    private bool _isRestored;

    public TabService(HttpClient client, ServerResolver resolver, TabSessionFactory sessions, IKeyValueStore store)
    {
        _client = client;
        _resolver = resolver;
        _sessions = sessions;
        _store = store;

        _tabs.Add(new());
        Active = _tabs[0];
    }

    public IReadOnlyList<AdminTab> Tabs => _tabs;

    public AdminTab Active { get; private set; }

    public event Action? Changed;

    public void Add()
    {
        AdminTab tab = new();
        _tabs.Add(tab);
        Active = tab;
        Changed?.Invoke();
    }

    public void Select(Guid tabID)
    {
        Active = _tabs.FirstOrDefault(x => x.ID == tabID) ?? Active;
        Changed?.Invoke();
    }

    public async Task Close(Guid tabID)
    {
        if (_tabs.FirstOrDefault(x => x.ID == tabID) is not { } tab) return;

        int index = _tabs.IndexOf(tab);
        _tabs.Remove(tab);
        if (_tabs.Count == 0) _tabs.Add(new());
        if (Active == tab) Active = _tabs[Math.Min(index, _tabs.Count - 1)];
        Save();
        Changed?.Invoke();

        if (tab is { Session: { } session, Address: { } address })
        {
            session.Changed -= RaiseChanged;
            await _sessions.Forget(tab.ID, address, session);
        }
    }

    /// <summary>Throws ApiException when nothing answers at the address or the sign-in is refused.</summary>
    public async Task SignIn(AdminTab tab, string typed, string email, string password)
    {
        (string address, ISessionService session) = await Open(tab, typed);
        await session.SignIn(email, password);
        Attach(tab, typed, address, session);
    }

    /// <summary>False when the user gave up in the browser.</summary>
    public async Task<bool> SignInWithGoogle(AdminTab tab, string typed, CancellationToken cancellationToken = default)
    {
        (string address, ISessionService session) = await Open(tab, typed);
        if (!await session.SignInWithGoogle(cancellationToken: cancellationToken)) return false;

        Attach(tab, typed, address, session);

        return true;
    }

    /// <summary>Brings the saved tabs back, once.</summary>
    public async Task Restore()
    {
        if (_isRestored) return;
        _isRestored = true;

        List<SavedTab> saved = Read();
        if (saved.Count == 0) return;

        _tabs.Clear();
        foreach (SavedTab item in saved)
        {
            AdminTab tab = new() { ID = item.ID };
            Bind(tab, item.Label, item.Address, _sessions.Create(item.ID, item.Address));
            tab.IsRestoring = true;
            _tabs.Add(tab);
        }

        Active = _tabs[0];
        Changed?.Invoke();

        await Task.WhenAll(_tabs.ToList().Select(Retry));
    }

    /// <summary>Tries again for a tab whose server could not be reached.</summary>
    public async Task Retry(AdminTab tab)
    {
        if (tab.Session is null) return;

        try
        {
            await tab.Session.TryRestore();
        }
        catch (Exception exception) when (exception is ApiException or JsonException)
        {
            // An answer that is neither yes nor no: the tab shows its sign-in form.
        }

        tab.IsRestoring = false;
        Changed?.Invoke();
    }

    private async Task<(string, ISessionService)> Open(AdminTab tab, string typed)
    {
        string address = await _resolver.Resolve(typed) ?? throw new ApiException(HttpStatusCode.NotFound, "No Noxy service answers at that address.");

        return (address, _sessions.Create(tab.ID, address));
    }

    private void Attach(AdminTab tab, string typed, string address, ISessionService session)
    {
        string label = typed.Trim().TrimEnd('/');
        int scheme = label.IndexOf(Uri.SchemeDelimiter, StringComparison.Ordinal);
        Bind(tab, scheme < 0 ? label : label[(scheme + Uri.SchemeDelimiter.Length)..], address, session);
        Save();
        Changed?.Invoke();
    }

    private void Bind(AdminTab tab, string label, string address, ISessionService session)
    {
        if (tab.Session is not null) tab.Session.Changed -= RaiseChanged;
        session.Changed += RaiseChanged;

        tab.Label = label;
        tab.Address = address;
        tab.Session = session;
        tab.Client = new(_client, address, session);
    }

    private void RaiseChanged()
    {
        Changed?.Invoke();
    }

    private void Save()
    {
        List<SavedTab> saved = [.. _tabs.Where(x => x.Address is not null).Select(x => new SavedTab(x.ID, x.Label, x.Address!))];
        _store.Set(StoreKey, JsonSerializer.Serialize(saved));
    }

    private List<SavedTab> Read()
    {
        try
        {
            return JsonSerializer.Deserialize<List<SavedTab>>(_store.Get(StoreKey) ?? "[]") ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
