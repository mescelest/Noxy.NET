using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

public sealed class FakeBaseTypeCatalog(GameData data) : IBaseTypeCatalog
{
    public GameData Data { get; } = data;
}
