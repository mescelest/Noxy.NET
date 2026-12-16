namespace Noxy.NET.Shared.Server.Entities;

public class EntityRefreshToken : BaseEntity
{
    public required string TokenHash { get; set; }
    public required DateTime TimeExpires { get; set; }
    public DateTime? TimeRevoked { get; set; }

    public required Guid UserID { get; set; }

    public bool IsRevoked => TimeRevoked is not null;

    public bool IsExpired(DateTime now)
    {
        return TimeExpires <= now;
    }
}
