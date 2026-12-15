namespace Noxy.NET.PoE2ItemFilter.WindowsApp;

public static class AppConstants
{
    public const string AppName = "Magpie";

    // As narrow as the media player's window: no screen of this app needs more.
    public const int WindowMinimumWidth = 880;

    public const string WindowPlacementKey = "windowPlacement";

    public const string FolderRecovery = "recovery";

    public const string FileGameData = "gamedata.db";

    public const string FileSettings = "settings.json";

    public const string AccountKey = "account";

    // A server that does not answer must not hold the app up for long.
    public const int ServerTimeoutSeconds = 15;
}
