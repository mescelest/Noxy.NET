using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

public class FakeAccountStorage : IAccountStorage
{
    public AccountData? Data { get; set; }

    public Task<AccountData?> Read() => Task.FromResult(Data);

    public Task Write(AccountData data)
    {
        Data = data;
        return Task.CompletedTask;
    }
}
