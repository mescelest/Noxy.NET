using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace Noxy.NET.MediaPlayer.AndroidApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // The app draws edge to edge, where Android no longer makes room for the keyboard by itself.
        if (FindViewById(Android.Resource.Id.Content) is { } content) ViewCompat.SetOnApplyWindowInsetsListener(content, new KeyboardInsetsListener());
    }
}
