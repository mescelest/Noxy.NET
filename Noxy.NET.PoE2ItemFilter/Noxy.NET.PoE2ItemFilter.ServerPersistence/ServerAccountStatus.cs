using Noxy.NET.Shared.Accounts;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public class ServerAccountStatus(IAccountUnitOfWorkFactory factoryUnitOfWork) : IAccountStatus
{
    public async Task<bool> IsActive(Guid userID, CancellationToken cancellationToken = default)
    {
        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();

        return await uow.Authentication.FindUserByID(userID, cancellationToken) is { State: UserStateEnum.Active };
    }
}
