using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// Text goes through the real store; the recovery copy is kept in memory and every call is counted.
public sealed class FakeFilterStore : IFilterStore
{
    private readonly FilterStore _inner = new(Path.GetTempPath());

    public RecoveryCopy? Copy { get; set; }

    public int DeleteCount { get; private set; }

    public List<Filter> WrittenList { get; } = [];

    public bool ThrowOnWrite { get; set; }

    public string SerializeFilter(Filter filter) => _inner.SerializeFilter(filter);

    public Filter? DeserializeFilter(string json) => _inner.DeserializeFilter(json);

    public string SerializeGroup(FilterGroupExport package) => _inner.SerializeGroup(package);

    public FilterGroupExport? DeserializeGroup(string json) => _inner.DeserializeGroup(json);

    public Task WriteRecovery(Filter filter)
    {
        if (ThrowOnWrite) throw new IOException("disk full");

        WrittenList.Add(filter);
        Copy = new(filter, DateTimeOffset.UtcNow);

        return Task.CompletedTask;
    }

    public Task<RecoveryCopy?> ReadRecovery() => Task.FromResult(Copy);

    public Task DeleteRecovery()
    {
        DeleteCount++;
        Copy = null;

        return Task.CompletedTask;
    }
}
