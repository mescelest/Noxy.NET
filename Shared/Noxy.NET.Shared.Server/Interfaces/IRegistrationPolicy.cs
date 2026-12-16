namespace Noxy.NET.Shared.Server.Interfaces;

/// <summary>What the host has saved about how new accounts are made.</summary>
public interface IRegistrationPolicy
{
    Task<RegistrationModeEnum> GetMode(IAccountUnitOfWork uow, CancellationToken cancellationToken = default);

    // The role a new account gets; null for none.
    Task<Guid?> GetDefaultRoleID(IAccountUnitOfWork uow, CancellationToken cancellationToken = default);
}
