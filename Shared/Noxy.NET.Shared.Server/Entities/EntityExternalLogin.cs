namespace Noxy.NET.Shared.Server.Entities;

/// <summary>
///     Links a user to an account at an external provider. <see cref="ProviderKey" /> is the provider's stable user id
///     (for Google, the "sub" claim), never the email.
/// </summary>
public class EntityExternalLogin : BaseEntity
{
    public required ExternalLoginProviderEnum Provider { get; set; }
    public required string ProviderKey { get; set; }

    public required Guid UserID { get; set; }
}
