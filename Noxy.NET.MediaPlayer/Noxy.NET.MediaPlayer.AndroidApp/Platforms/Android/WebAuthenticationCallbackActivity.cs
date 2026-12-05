using Android.App;
using Android.Content;
using Android.Content.PM;

namespace Noxy.NET.MediaPlayer.AndroidApp;

// Catches the redirect of the Google sign-in and hands it to the pending WebAuthenticator call.
[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter([Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable], DataScheme = AppConstants.RedirectScheme, DataPath = AppConstants.RedirectPath)]
public class WebAuthenticationCallbackActivity : WebAuthenticatorCallbackActivity { }
