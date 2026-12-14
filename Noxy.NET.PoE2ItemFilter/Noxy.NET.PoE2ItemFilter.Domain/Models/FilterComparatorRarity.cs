using Noxy.NET.PoE2ItemFilter.Domain.Abstractions;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record FilterComparatorRarity : FilterEntity
{
    public FilterRarityTypeEnum Value { get; init; }
    public FilterComparatorTypeEnum FilterComparatorType { get; init; }

    public static FilterComparatorRarity Default => new() { Value = FilterRarityTypeEnum.Normal };

    public override string ToString()
    {
        return $"{FilterComparatorType.ToFilterString()} {Value.ToFilterString()}";
    }
}
