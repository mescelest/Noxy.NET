using AndroidX.Core.View;
using Object = Java.Lang.Object;
using View = Android.Views.View;

namespace Noxy.NET.MediaPlayer.AndroidApp;

// Ends the app above the keyboard while it is out, so the mini player and the bottom bar stay in view.
public class KeyboardInsetsListener : Object, IOnApplyWindowInsetsListener
{
    public WindowInsetsCompat? OnApplyWindowInsets(View? view, WindowInsetsCompat? insets)
    {
        view?.SetPadding(0, 0, 0, insets?.GetInsets(WindowInsetsCompat.Type.Ime())?.Bottom ?? 0);
        return insets;
    }
}
