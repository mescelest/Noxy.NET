namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The new role button is in the header and the roles are on the page: this tells the page that there is one more.
public class RoleListNotifier
{
    public event Action? Changed;

    public void Raise()
    {
        Changed?.Invoke();
    }
}
