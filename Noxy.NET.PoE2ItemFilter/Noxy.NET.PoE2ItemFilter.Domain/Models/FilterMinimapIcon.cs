using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

public record FilterMinimapIcon(FilterColorNameEnum Color, FilterIconSizeEnum Size, FilterIconShapeEnum Shape)
{
    public static FilterMinimapIcon Default => new(FilterColorNameEnum.Red, FilterIconSizeEnum.Small, FilterIconShapeEnum.Diamond);

    public override string ToString()
    {
        return $"{Size.ToFilterString()} {Color.ToFilterString()} {Shape.ToFilterString()}";
    }
}
