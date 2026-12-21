namespace Noxy.NET.Deploy.Services;

public static class HostKeyPolicy
{
    public static HostKeyDecisionEnum Check(string? saved, string offered)
    {
        if (saved is null) return HostKeyDecisionEnum.AskUser;
        return saved == offered ? HostKeyDecisionEnum.Trust : HostKeyDecisionEnum.Reject;
    }
}
