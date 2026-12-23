namespace Noxy.NET.IdleGame.WindowsApp;

public static class AppConstants
{
    public const string AppName = "IdleGame";

    public const int WindowMinimumWidth = 880;

    // The name the game's server answers the status check with.
    public const string ServerName = "Noxy.NET.IdleGame";

    public const string ServerAddressKey = "idlegame-serverAddress";
    public const string ServerAddressListKey = "idlegame-serverAddressList";
    public const string RefreshTokenKey = "idlegame-refreshToken";
    public const string SignInMethodKey = "idlegame-signInMethod";

    public const string DefaultServerAddress = "http://localhost:5193";

    // A server that does not answer must not hold the app up for long.
    public const int ServerTimeoutSeconds = 15;

    // The least time between two questions to the server when a cycle has run out.
    public const int DuePollSeconds = 3;
}
