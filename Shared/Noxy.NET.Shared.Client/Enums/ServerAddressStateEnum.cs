namespace Noxy.NET.Shared.Client;

// What checking a typed server address found.
public enum ServerAddressStateEnum
{
    // Empty, or not an address the app can use.
    Invalid,

    // A Noxy MediaPlayer server answered.
    Reachable,

    // Nothing answered, or something else did.
    Unreachable
}
