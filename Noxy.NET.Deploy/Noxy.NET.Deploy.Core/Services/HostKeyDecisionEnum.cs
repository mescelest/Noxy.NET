namespace Noxy.NET.Deploy.Services;

public enum HostKeyDecisionEnum
{
    // No key is saved yet: the user confirms the fingerprint once.
    AskUser,
    Trust,

    // The server shows another key than the saved one.
    Reject
}
