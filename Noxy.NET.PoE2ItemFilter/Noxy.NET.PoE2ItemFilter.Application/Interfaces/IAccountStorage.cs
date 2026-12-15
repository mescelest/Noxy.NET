using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

public interface IAccountStorage
{
    Task<AccountData?> Read();

    Task Write(AccountData data);
}
