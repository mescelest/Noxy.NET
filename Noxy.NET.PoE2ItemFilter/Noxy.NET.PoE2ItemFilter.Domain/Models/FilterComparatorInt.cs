using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record FilterComparatorInt : FilterEntity
{
    public int Value { get; init; }
    public FilterComparatorTypeEnum FilterComparatorType { get; init; }

    public static FilterComparatorInt Default => new() { Value = 0 };

    public override string ToString()
    {
        return $"{FilterComparatorType.ToFilterString()} {Value}";
    }
}
