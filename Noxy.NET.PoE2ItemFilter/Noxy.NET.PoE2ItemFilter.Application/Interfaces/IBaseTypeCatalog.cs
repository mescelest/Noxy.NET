using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The base types of the game. Where they come from is not the concern of the screens.
public interface IBaseTypeCatalog
{
    GameData Data { get; }
}
