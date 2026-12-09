namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The save and discard buttons are in the header and the song being edited is on the page: the page hands over what the buttons need and the buttons call back.
public class SongEditSession
{
    private Func<Task>? _save;
    private Action? _discard;

    public event Action? Changed;

    public bool CanSave { get; private set; }

    public bool IsSaving { get; private set; }

    public void Set(bool canSave, bool isSaving, Func<Task> save, Action discard)
    {
        CanSave = canSave;
        IsSaving = isSaving;
        _save = save;
        _discard = discard;
        Changed?.Invoke();
    }

    public void Clear()
    {
        CanSave = false;
        IsSaving = false;
        _save = null;
        _discard = null;
        Changed?.Invoke();
    }

    public Task Save() => _save is null ? Task.CompletedTask : _save();

    public void Discard()
    {
        _discard?.Invoke();
    }
}
