namespace Noxy.NET.MediaPlayer.AndroidApp;

public static class AppConstants
{
    // The Android OAuth client in Google Cloud Console (package name plus the SHA-1 of the signing key). A client ID is public, and an Android client has no secret.
    public const string AndroidClientId = "183545471248-4gae5mn0otdtpjf153gg7o88hshbt9l9.apps.googleusercontent.com";

    // Google sends the browser back to the package name as a scheme (the client's "custom URI scheme" setting must be on). The manifest sends it on to the app.
    public const string RedirectScheme = "com.noxy.net.mediaplayer";

    public const string RedirectPath = "/oauth2redirect";

    public const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";

    public const string TokenEndpoint = "https://oauth2.googleapis.com/token";

    public const string Scope = "openid email";
}
