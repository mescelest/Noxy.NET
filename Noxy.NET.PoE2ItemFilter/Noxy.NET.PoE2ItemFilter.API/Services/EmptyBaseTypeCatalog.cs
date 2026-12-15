using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.API.Services;

public class EmptyBaseTypeCatalog : IBaseTypeCatalog
{
    public GameData Data { get; } = new([], []);
}
