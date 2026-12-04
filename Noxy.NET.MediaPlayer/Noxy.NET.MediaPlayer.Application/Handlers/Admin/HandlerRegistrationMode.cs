using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerRegistrationMode(IUnitOfWorkFactory factoryUnitOfWork) : IQueryHandler<QueryRegistrationMode, ResponseRegistrationMode>
{
    public async ValueTask<ResponseRegistrationMode> Handle(QueryRegistrationMode query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        return new() { Mode = (await uow.Admin.GetServerSetting(cancellationToken)).RegistrationMode };
    }
}
