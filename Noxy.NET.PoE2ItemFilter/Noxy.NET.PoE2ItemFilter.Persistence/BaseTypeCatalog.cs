using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Persistence.Constants;

namespace Noxy.NET.PoE2ItemFilter.Persistence;

// The base types as they are kept in code. The game data moves to a database in a later step: the screens only know IBaseTypeCatalog.
public class BaseTypeCatalog : IBaseTypeCatalog
{
    public IReadOnlyDictionary<string, IReadOnlyList<string>> BaseTypes => BaseTypeConstants.BaseTypes;
}
