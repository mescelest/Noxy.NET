namespace Noxy.NET.Accounts;

public class ResponseInviteOptions
{
    public required List<int> ExpiryMinutesList { get; init; }
    public required int DefaultMinutes { get; init; }
}
