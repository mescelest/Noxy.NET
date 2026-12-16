namespace Noxy.NET.Shared.Server.Persistence;

public static class AccountMapper
{
    public static EntityExternalLogin Map(TableExternalLogin table)
    {
        return new()
        {
            ID = table.ID,
            TimeCreated = table.TimeCreated,
            Provider = table.Provider,
            ProviderKey = table.ProviderKey,
            UserID = table.UserID
        };
    }

    public static EntityRefreshToken Map(TableRefreshToken table)
    {
        return new()
        {
            ID = table.ID,
            TimeCreated = table.TimeCreated,
            TokenHash = table.TokenHash,
            TimeExpires = table.TimeExpires,
            TimeRevoked = table.TimeRevoked,
            UserID = table.UserID
        };
    }

    public static EntityUser Map(TableUser table)
    {
        return new()
        {
            ID = table.ID,
            TimeCreated = table.TimeCreated,
            Email = table.Email,
            IsEmailVerified = table.IsEmailVerified,
            PasswordHash = table.PasswordHash,
            ExternalLoginList = [.. table.ExternalLoginList.Select(Map)],
            RoleID = table.RoleID,
            State = table.State,
            TimeRemoved = table.TimeRemoved,
            InviteID = table.InviteID
        };
    }

    public static EntityInvite Map(TableInvite table)
    {
        return new()
        {
            ID = table.ID,
            TimeCreated = table.TimeCreated,
            EmailBound = table.EmailBound,
            CodeHash = table.CodeHash,
            CreatedByUserID = table.CreatedByUserID,
            TimeExpires = table.TimeExpires,
            UsedByUserID = table.UsedByUserID,
            TimeRevoked = table.TimeRevoked
        };
    }

    public static TableExternalLogin Map(EntityExternalLogin entity)
    {
        return new()
        {
            ID = entity.ID,
            TimeCreated = entity.TimeCreated,
            Provider = entity.Provider,
            ProviderKey = entity.ProviderKey,
            UserID = entity.UserID
        };
    }

    public static TableRefreshToken Map(EntityRefreshToken entity)
    {
        return new()
        {
            ID = entity.ID,
            TimeCreated = entity.TimeCreated,
            TokenHash = entity.TokenHash,
            TimeExpires = entity.TimeExpires,
            TimeRevoked = entity.TimeRevoked,
            UserID = entity.UserID
        };
    }

    public static TableUser Map(EntityUser entity)
    {
        return new()
        {
            ID = entity.ID,
            TimeCreated = entity.TimeCreated,
            Email = entity.Email,
            IsEmailVerified = entity.IsEmailVerified,
            PasswordHash = entity.PasswordHash,
            ExternalLoginList = [.. entity.ExternalLoginList.Select(Map)],
            RoleID = entity.RoleID,
            State = entity.State,
            TimeRemoved = entity.TimeRemoved,
            InviteID = entity.InviteID
        };
    }

    public static TableInvite Map(EntityInvite entity)
    {
        return new()
        {
            ID = entity.ID,
            TimeCreated = entity.TimeCreated,
            EmailBound = entity.EmailBound,
            CodeHash = entity.CodeHash,
            CreatedByUserID = entity.CreatedByUserID,
            TimeExpires = entity.TimeExpires,
            UsedByUserID = entity.UsedByUserID,
            TimeRevoked = entity.TimeRevoked
        };
    }
}
