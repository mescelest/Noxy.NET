namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A group of base types as the picker shows it, in the order it shows them.
public sealed record BaseTypeCategory(string Name, IReadOnlyList<BaseType> BaseTypeList);
