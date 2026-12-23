using Microsoft.Extensions.Options;
using Noxy.NET.IdleGame.API.Configurations;

namespace Noxy.NET.IdleGame.API.Services;

/// <summary>Who may register comes from the settings; the server has no roles.</summary>
public class ServerRegistrationPolicy(IOptions<ConfigGameRegistration> config) : IRegistrationPolicy
{
    public Task<RegistrationModeEnum> GetMode(IAccountUnitOfWork uow, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(config.Value.Mode);
    }

    public Task<Guid?> GetDefaultRoleID(IAccountUnitOfWork uow, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Guid?>(null);
    }
}
