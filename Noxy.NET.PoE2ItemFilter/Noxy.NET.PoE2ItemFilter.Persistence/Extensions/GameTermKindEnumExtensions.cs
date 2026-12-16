using Noxy.NET.Shared.Extensions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Extensions;

public static class GameTermKindEnumExtensions
{
    extension(GameTermKindEnum kind)
    {
        // The ID of a term: the same for the same kind and first name, on every machine, so filters can be passed around.
        public Guid ToTermID(string name) => $"{kind}:{name}".ToDeterministicGuid();
    }
}
