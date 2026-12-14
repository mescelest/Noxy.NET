using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

// The filter that is open.
[FeatureState]
public record FilterState
{
    public Filter Filter { get; init; } = new()
    {
        Name = "MyFilter",
        GroupList = [FilterGroup.Default],
        CustomColorCollection = new Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>
        {
            [FilterColorTypeEnum.Border] = [FilterColor.DefaultBorder],
            [FilterColorTypeEnum.Text] = [FilterColor.DefaultText],
            [FilterColorTypeEnum.Background] = [FilterColor.DefaultBackground],
        }
    };

    // The same state for the same filter, so an edit that changes nothing is no change to anyone.
    public FilterState WithFilter(Filter filter) => ReferenceEquals(Filter, filter) ? this : this with { Filter = filter };
}
