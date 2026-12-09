namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The new invite button is in the header and the invites are on the page: this tells the page that there is one more.
public class InviteListNotifier
{
    public event Action? Changed;

    public void Raise()
    {
        Changed?.Invoke();
    }
}
