using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.MediaPlayer.Application.Interfaces;

public interface IUnitOfWorkFactory : IAccountUnitOfWorkFactory
{
    new IUnitOfWork Create();

    IAccountUnitOfWork IAccountUnitOfWorkFactory.Create()
    {
        return Create();
    }
}
