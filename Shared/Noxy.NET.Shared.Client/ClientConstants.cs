namespace Noxy.NET.Shared.Client;

public static class ClientConstants
{
    // How long a typed server address is left alone before it is checked, and how long the check waits for an answer.
    public const int ServerCheckDelayMilliseconds = 350;
    public const int ProbeTimeoutSeconds = 5;

    // An access token that expires within this many seconds is refreshed before it is used.
    public const int RefreshMarginSeconds = 60;

    public const int HttpTimeoutSeconds = 30;
}
