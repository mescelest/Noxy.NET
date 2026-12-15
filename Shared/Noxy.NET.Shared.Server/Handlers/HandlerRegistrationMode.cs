using Mediator;

namespace Noxy.NET.Server.Handlers;

public class HandlerRegistrationMode(IAccountUnitOfWorkFactory factoryUnitOfWork, IRegistrationPolicy policy) : IQueryHandler<QueryRegistrationMode, ResponseRegistrationMode>
{
    public async ValueTask<ResponseRegistrationMode> Handle(QueryRegistrationMode query, CancellationToken cancellationToken)
    {
        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();

        return new() { Mode = await policy.GetMode(uow, cancellationToken) };
    }
}
